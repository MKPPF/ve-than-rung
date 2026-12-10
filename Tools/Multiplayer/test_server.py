"""Multiplayer acceptance checks with independent HTTP clients."""

from contextlib import closing, contextmanager
import http.client
import json
from pathlib import Path
import sqlite3
from tempfile import TemporaryDirectory
import threading
import time
import unittest

from server import OnlineServer, PRESENCE_TTL


PASSWORD = "test-ĐăngNhập#42"
ALICE_POSE = {"x": -5.5, "y": 0, "hero": "ThanhGiong", "facingX": 1, "facingY": 0, "moving": False}
BOB_POSE = {"x": 2.0, "y": -0.5, "hero": "SonTinh", "facingX": 0, "facingY": 1, "moving": True}


@contextmanager
def running_server(database):
    with OnlineServer(("127.0.0.1", 0), database) as server:
        listener = threading.Thread(target=server.serve_forever, kwargs={"poll_interval": 0.05})
        listener.start()
        try:
            yield server
        finally:
            server.shutdown()
            listener.join()


class Client:
    def __init__(self, server, test):
        self.port = server.server_port
        self.test = test
        self.token = ""

    def request(self, path, body=None, status=200, method="POST"):
        connection = http.client.HTTPConnection("127.0.0.1", self.port, timeout=12)
        headers = {"Content-Type": "application/json"}
        if self.token:
            headers["Authorization"] = "Bearer " + self.token
        try:
            connection.request(method, path, json.dumps(body or {}).encode("utf-8"), headers)
            response = connection.getresponse()
            data = json.loads(response.read().decode("utf-8"))
            self.test.assertEqual(response.status, status, data)
            return data
        finally:
            connection.close()

    def sign_in(self, username, register=True):
        action = "register" if register else "login"
        response = self.request("/v1/" + action, {"username": username, "password": PASSWORD})
        self.token = response["token"]
        return response["username"]

    def state(self, lobby=True, after_chat=0, include_direct=None, pose=None):
        body = {"inLobby": lobby, "afterChat": after_chat}
        if include_direct is not None:
            body["includeDirect"] = include_direct
        if pose is not None:
            body["lobbyPose"] = pose
        return self.request("/v1/state", body)

    def input(self, x, y, attack=False, skill=None):
        body = {"dx": x, "dy": y, "attack": attack}
        if skill is not None:
            body["skill"] = skill
        return self.request("/v1/arena/input", body)["arena"]


class MultiplayerTests(unittest.TestCase):
    def setUp(self):
        self.workspace = self.enterContext(TemporaryDirectory())
        self.database = Path(self.workspace) / "test.sqlite3"
        self.server = self.enterContext(running_server(self.database))
        self.alice = Client(self.server, self)
        self.bob = Client(self.server, self)

    def join_lobby(self):
        self.alice.sign_in("Alice")
        self.bob.sign_in("Bob")
        self.alice.state()
        self.assertEqual(self.bob.state()["players"], [{"username": "Alice"}])
        self.assertEqual(self.alice.state()["players"], [{"username": "Bob"}])

    def accept_challenge(self):
        self.alice.request("/v1/challenge", {"target": "Bob"})
        invite = self.bob.state()["incoming"][0]
        self.bob.request("/v1/respond", {"id": invite["id"], "accept": True})
        ours, theirs = self.alice.state(False)["arena"], self.bob.state(False)["arena"]
        self.assertEqual(ours["id"], theirs["id"])
        self.assertEqual(ours["you"], theirs["opponent"])
        self.assertEqual(theirs["you"], ours["opponent"])
        self.assertEqual(ours["status"], "active")
        return ours["id"]

    def test_register_sign_in_revoke_and_persist_accounts(self):
        health = self.alice.request("/health", method="GET")
        self.assertTrue(health["ok"])
        self.assertTrue(health["directChat"])
        self.assertRegex(health["serverId"], r"^[0-9a-f]{24}$")
        self.alice.request("/v1/state", {"inLobby": True}, status=401)
        self.assertEqual(self.alice.sign_in("Alice"), "Alice")
        self.assertEqual(self.bob.sign_in("Bob"), "Bob")
        self.assertNotEqual(self.alice.token, self.bob.token)
        auth = {"username": "ALICE", "password": PASSWORD}
        duplicate = self.bob.request("/v1/register", auth, status=409)
        self.assertEqual(duplicate["code"], "username_taken")
        self.bob.request("/v1/login", {"username": "Alice", "password": "incorrect"}, status=401)
        with running_server(self.database) as restarted:
            returning_client = Client(restarted, self)
            returning_client.token = self.alice.token
            returning_client.request("/v1/state", status=401)
            self.assertEqual(returning_client.sign_in("ALICE", register=False), "Alice")
            self.assertEqual(returning_client.state()["serverId"], health["serverId"])
        newer_client = Client(self.server, self)
        newer_client.sign_in("Alice", register=False)
        self.alice.request("/v1/state", status=401)
        newer_client.request("/v1/logout")
        newer_client.request("/v1/state", status=401)
        self.bob.state()
        with closing(sqlite3.connect(self.database)) as connection:
            rows = connection.execute("SELECT salt, digest FROM accounts ORDER BY key").fetchall()
        self.assertEqual(len(rows), 2)
        self.assertTrue(all(len(salt) == 16 and len(digest) == 32 for salt, digest in rows))
        self.assertNotEqual(rows[0][0], rows[1][0])
        self.assertNotEqual(rows[0][1], rows[1][1])

    def test_chat_presence_history_and_limits(self):
        self.join_lobby()
        message = "  Xin chào!\n Chào mừng.\u202e  "
        self.alice.request("/v1/chat", {"text": message, "username": "Bob"})
        chat = self.bob.state()["chat"]
        self.assertEqual(chat, [{"id": 1, "username": "Alice", "text": "Xin chào! Chào mừng."}])
        self.assertEqual(self.alice.state(after_chat=1)["chat"], [])
        self.bob.request("/v1/chat", {"text": "  "}, status=400)
        self.bob.request("/v1/chat", {"text": "x" * 241}, status=400)
        for _ in range(4):
            self.alice.request("/v1/chat", {"text": "Mời vào đấu!"})
        limited = self.alice.request("/v1/chat", {"text": "Lần sáu."}, status=429)
        self.assertEqual(limited["code"], "too_many_requests")
        self.bob.state(False)
        self.assertEqual(self.alice.state()["players"], [])
        self.bob.request("/v1/chat", {"text": "Ngoài sảnh."}, status=409)

    def test_direct_chat_is_visible_only_to_opted_in_participants(self):
        self.join_lobby()
        spectator = Client(self.server, self)
        spectator.sign_in("Lan")
        spectator.state()
        self.alice.request("/v1/chat", {"text": "Cả sảnh", "target": ""})
        self.alice.request("/v1/chat", {"text": "Chào Bob", "target": "bOB", "username": "Lan"})
        self.bob.request("/v1/chat", {"text": "Chào Alice", "target": "Alice"})
        spectator.request("/v1/chat", {"text": "Riêng cho Alice", "target": "Alice"})
        public = {"id": 1, "username": "Alice", "text": "Cả sảnh"}
        first = {"id": 2, "username": "Alice", "text": "Chào Bob", "target": "Bob"}
        reply = {"id": 3, "username": "Bob", "text": "Chào Alice", "target": "Alice"}
        separate = {"id": 4, "username": "Lan", "text": "Riêng cho Alice", "target": "Alice"}

        self.assertEqual(self.alice.state()["chat"], [public])
        self.assertEqual(self.bob.state(include_direct=False)["chat"], [public])
        self.assertEqual(self.alice.state(include_direct=True)["chat"], [public, first, reply, separate])
        self.assertEqual(self.bob.state(include_direct=True)["chat"], [public, first, reply])
        self.assertEqual(spectator.state(include_direct=True)["chat"], [public, separate])
        self.assertEqual(self.bob.state(after_chat=2, include_direct=True)["chat"], [reply])
        self.assertEqual(self.bob.state(False, include_direct=True)["chat"], [])
        self.alice.request("/v1/chat", {"text": "Đã rời sảnh", "target": "Bob"}, status=409)
        self.alice.request("/v1/chat", {"text": "Không hợp lệ", "target": True}, status=400)
        self.alice.request("/v1/chat", {"text": "Không gửi cho mình", "target": "ALICE"}, status=409)
        self.alice.request("/v1/state", {"inLobby": True, "includeDirect": "true"}, status=400)

        with running_server(self.database) as restarted:
            returning_client = Client(restarted, self)
            returning_client.sign_in("Alice", register=False)
            previous = self.alice.state(include_direct=True)
            current = returning_client.state(include_direct=True)
            self.assertTrue(current["directChat"])
            self.assertEqual(current["serverId"], previous["serverId"])
            self.assertEqual(current["chat"], [])

    def test_invites_decline_privacy_accept_and_forfeit(self):
        self.join_lobby()
        extra = Client(self.server, self)
        extra.sign_in("Lan")
        extra.state()
        self.alice.request("/v1/challenge", {"target": "Bob"})
        bob_invite = self.bob.state()["incoming"][0]
        self.assertEqual(bob_invite["username"], "Alice")
        self.assertEqual(self.alice.state()["outgoing"], [{"id": bob_invite["id"], "username": "Bob"}])
        self.alice.request("/v1/challenge", {"target": "Lan"}, status=409)
        self.assertEqual(extra.state()["incoming"], [])
        extra.request("/v1/respond", {"id": bob_invite["id"], "accept": True}, status=409)
        self.bob.request("/v1/respond", {"id": bob_invite["id"], "accept": False})
        self.assertEqual(self.alice.state()["outgoing"], [])
        self.assertIsNone(self.bob.state()["arena"])
        match = self.accept_challenge()
        self.assertEqual(extra.state()["players"], [])
        self.assertIsNone(extra.state()["arena"])
        extra.request("/v1/arena/input", {"dx": 0, "dy": 0, "attack": True}, status=409)
        self.bob.request("/v1/arena/leave")
        self.assertIsNone(self.bob.state()["arena"])
        outcome = self.alice.input(0, 0)
        self.assertEqual(outcome["id"], match)
        self.assertEqual(outcome["status"], "finished")
        self.assertEqual(outcome["winner"], "Alice")
        self.assertEqual(outcome["reason"], "forfeit")
        self.alice.request("/v1/arena/leave")
        self.assertIsNone(self.alice.state()["arena"])
        self.assertEqual(self.bob.state()["players"], [{"username": "Alice"}, {"username": "Lan"}])

    def test_shared_lobby_updates_positions_and_keeps_chat_only_clients_separate(self):
        self.join_lobby()
        spectator = Client(self.server, self)
        spectator.sign_in("Lan")
        self.assertEqual(self.alice.state(pose=ALICE_POSE)["lobbyPlayers"], [])
        alice_pose = {"username": "Alice", **ALICE_POSE}
        self.assertEqual(self.bob.state(pose=BOB_POSE)["lobbyPlayers"], [alice_pose])
        moved = {**BOB_POSE, "x": 3.4, "y": -1.25, "facingX": 0.6, "facingY": -0.8}
        self.bob.state(pose=moved)
        alice = self.alice.state(pose=ALICE_POSE)
        self.assertEqual(alice["players"], [{"username": "Bob"}])
        self.assertEqual(alice["lobbyPlayers"], [{"username": "Bob", **moved}])
        lan = spectator.state()
        self.assertEqual(lan["players"], [{"username": "Alice"}, {"username": "Bob"}])
        self.assertEqual(lan["lobbyPlayers"], [])

        self.bob.request("/v1/state", {"inLobby": True, "lobbyPose": None})
        alice = self.alice.state(pose=ALICE_POSE)
        self.assertIn({"username": "Bob"}, alice["players"])
        self.assertEqual(alice["lobbyPlayers"], [])
        self.bob.state(pose=BOB_POSE)
        with self.server.game.lock:
            self.server.game.sessions["bob"].lobby_pose_expires = time.monotonic() - 1
        self.assertEqual(self.alice.state(pose=ALICE_POSE)["lobbyPlayers"], [])
        self.bob.state(pose=BOB_POSE)
        self.assertEqual(len(self.alice.state(pose=ALICE_POSE)["lobbyPlayers"]), 1)
        self.bob.state(False, pose=BOB_POSE)
        alice = self.alice.state(pose=ALICE_POSE)
        self.assertNotIn({"username": "Bob"}, alice["players"])
        self.assertEqual(alice["lobbyPlayers"], [])

    def test_shared_lobby_rejects_invalid_poses_and_clears_on_duel(self):
        self.join_lobby()
        observer = Client(self.server, self)
        observer.sign_in("Lan")
        observer.state(pose={**ALICE_POSE, "hero": "AnDuongVuong"})
        self.alice.state(pose=ALICE_POSE)
        self.bob.state(pose=BOB_POSE)
        for changes in ({"x": 13.1}, {"y": float("nan")}, {"hero": []}, {"hero": "UnknownHero"},
                        {"facingX": True}, {"facingY": 2}, {"moving": 1}):
            with self.subTest(changes=changes):
                error = self.bob.request("/v1/state", {"inLobby": True, "lobbyPose": {**BOB_POSE, **changes}},
                                         status=400)
                self.assertEqual(error["code"], "invalid_payload")
        self.alice.request("/v1/challenge", {"target": "Bob"})
        invite = self.bob.state(pose=BOB_POSE)["incoming"][0]
        self.bob.request("/v1/respond", {"id": invite["id"], "accept": True})
        self.assertEqual(observer.state(pose=ALICE_POSE)["lobbyPlayers"], [])
        active_arena = self.alice.state(pose=ALICE_POSE)
        self.assertIsNotNone(active_arena["arena"])
        self.assertEqual(active_arena["lobbyPlayers"], [])
        self.alice.request("/v1/arena/leave")
        self.bob.request("/v1/arena/leave")
        self.assertEqual(observer.state(pose=ALICE_POSE)["lobbyPlayers"], [])
        self.alice.state(pose=ALICE_POSE)
        self.assertEqual(observer.state(pose=ALICE_POSE)["lobbyPlayers"], [{"username": "Alice", **ALICE_POSE}])
        self.alice.request("/v1/logout")
        self.assertEqual(observer.state(pose=ALICE_POSE)["lobbyPlayers"], [])

    def test_arena_moves_clamps_inputs_and_completes_knockout(self):
        self.join_lobby()
        self.accept_challenge()
        invalid = self.alice.request("/v1/arena/input", {"dx": 2, "dy": 0, "attack": False}, status=400)
        self.assertEqual(invalid["code"], "invalid_payload")
        waiting = self.alice.input(1, 0, True)
        self.assertFalse(waiting["started"])
        time.sleep(0.15)
        waiting = self.alice.input(1, 0, True)
        self.assertEqual(waiting["you"]["x"], -3.0)
        self.assertEqual(waiting["you"]["attackSeq"], 0)
        started = self.bob.input(0, 0)
        self.assertTrue(started["started"])
        self.assertEqual(started["manaCosts"], [])
        self.assertEqual(self.alice.input(0, 0, True)["opponent"]["hp"], 100)
        self.alice.input(1, 0)
        time.sleep(0.55)
        coasted = self.alice.state(False)["arena"]["you"]["x"]
        self.assertTrue(-3 < coasted < -1, coasted)
        time.sleep(0.10)
        self.assertEqual(self.alice.state(False)["arena"]["you"]["x"], coasted)
        deadline = time.monotonic() + 4
        while time.monotonic() < deadline:
            frame = self.alice.input(1, 0)
            gap = frame["opponent"]["x"] - frame["you"]["x"]
            if gap < 0.85:
                break
            time.sleep(0.06)
        else:
            self.fail("Alice did not move within melee distance of Bob")
        self.assertGreaterEqual(gap, 0.63)
        self.assertEqual(frame["opponent"]["hp"], 100)
        self.assertEqual(self.bob.state(False)["arena"]["opponent"]["username"], "Alice")
        deadline = time.monotonic() + 7
        while time.monotonic() < deadline:
            frame = self.alice.input(0, 0, True)
            if frame["status"] == "finished":
                break
            time.sleep(0.06)
        else:
            self.fail("Server did not complete the duel via HP depletion")
        self.assertEqual(frame["you"]["hp"], 100)
        self.assertEqual(frame["opponent"]["hp"], 0)
        self.assertEqual(frame["winner"], "Alice")
        self.assertEqual(frame["reason"], "knockout")
        self.assertEqual(self.bob.state(False)["arena"]["you"]["hp"], 0)
        self.bob.request("/v1/arena/leave")
        self.assertEqual(self.alice.state(False)["arena"]["winner"], "Alice")

    def test_arena_skills_resolve_mana_cooldowns_and_effects_on_both_clients(self):
        self.join_lobby()
        self.accept_challenge()
        for bad_slot in [True, -1, 5, "1"]:
            self.alice.request("/v1/arena/input", {"dx": 0, "dy": 0, "attack": False, "skill": bad_slot}, status=400)
        self.alice.input(0, 0, skill=1)
        self.alice.input(0, 0, skill=1)
        ready = self.bob.input(0, 0, skill=0)
        self.assertEqual(ready["opponent"]["skillSeq"], 0)
        self.assertEqual(len(ready["manaCosts"]), 4)

        def wait_for(client, condition):
            deadline = time.monotonic() + 2
            while time.monotonic() < deadline:
                state = client.state(False)["arena"]
                if condition(state):
                    return state
                time.sleep(0.025)
            self.fail("The server did not publish the expected skill result")

        self.alice.input(0, 0, skill=3)
        self.bob.input(0, 0, skill=4)
        ward = wait_for(self.bob, lambda state: state["you"]["shieldRemaining"] > 0)
        self.assertEqual(ward["you"]["lastSkill"], 4)
        self.assertEqual(ward["opponent"]["skillSeq"], 0)
        self.assertEqual(ward["opponent"]["mana"], 100)
        self.alice.input(0, 0, skill=1)
        fired = wait_for(self.bob, lambda state: state["opponent"]["fireball"] is not None)
        self.assertLess(fired["opponent"]["mana"], 100)
        self.assertGreater(fired["opponent"]["cooldowns"][0], 1)
        self.alice.input(0, 0, skill=1)
        hit = wait_for(self.bob, lambda state: state["opponent"]["impactSeq"] == 1)
        self.assertEqual(hit["opponent"]["skillSeq"], 1)
        self.assertEqual(hit["you"]["hp"], 87)
        self.assertEqual(self.alice.state(False)["arena"]["opponent"]["hp"], 87)

        self.bob.input(0, 0, skill=3)
        healed = wait_for(self.alice, lambda state: state["opponent"]["lastSkill"] == 3)
        self.assertEqual(healed["opponent"]["hp"], 100)
        self.assertGreater(healed["opponent"]["cooldowns"][2], 1)

        self.alice.input(0, 0, skill=2)
        dashed = wait_for(self.bob, lambda state: state["opponent"]["lastSkill"] == 2)
        self.assertGreater(dashed["opponent"]["x"], -0.3)
        self.assertEqual(dashed["you"]["hp"], 100)
        self.assertGreater(dashed["opponent"]["cooldowns"][1], 1)

        with self.server.game.lock:
            self.server.game.membership["alice"].fighters["alice"].mana = 0
        self.alice.input(0, 0, skill=4)
        time.sleep(0.4)
        self.alice.input(0, 0, skill=4)
        time.sleep(0.10)
        self.assertEqual(self.alice.state(False)["arena"]["you"]["skillSeq"], 2)

    def test_disconnected_fighter_is_removed_without_losing_result(self):
        self.join_lobby()
        self.accept_challenge()
        with self.server.game.lock:
            self.server.game.sessions["bob"].last_seen -= PRESENCE_TTL + 1
        deadline = time.monotonic() + 2
        while time.monotonic() < deadline:
            outcome = self.alice.state(False)["arena"]
            if outcome["status"] == "finished":
                break
            time.sleep(0.05)
        else:
            self.fail("Server did not resolve the disconnected player")
        self.assertEqual((outcome["winner"], outcome["reason"]), ("Alice", "disconnect"))
        self.assertIsNone(self.bob.state()["arena"])


if __name__ == "__main__":
    unittest.main()
