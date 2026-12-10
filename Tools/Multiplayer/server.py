"""Small self-hosted lobby, chat, and two-player duel service."""

import argparse
from collections import OrderedDict, defaultdict, deque
from contextlib import closing
from dataclasses import dataclass, field
import hashlib
import hmac
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import math
from pathlib import Path
import re
import secrets
import sqlite3
import ssl
import threading
import time
import unicodedata


PASSWORD_ITERATIONS = 600_000
USERNAME_PATTERN = re.compile(r"[A-Za-z0-9_]{3,24}")
SESSION_TTL = 24 * 60 * 60
PRESENCE_TTL = 15
LOBBY_POSE_TTL = 3
INVITE_TTL = 30
RESULT_TTL = 120
INPUT_TTL = 0.4
TICK_SECONDS = 0.05
MAX_BODY = 8192
CHAT_HISTORY = 60
DIRECT_THREAD_HISTORY = 24
DIRECT_THREAD_LIMIT = 128
# The generated Lobby background covers a 26 by 15.6 unit area.
LOBBY_HALF_WIDTH = 13.0
LOBBY_HALF_HEIGHT = 7.8
LOBBY_HEROES = {"ForestWarrior", "ThanhGiong", "SonTinh", "AnDuongVuong"}
ARENA_HALF_WIDTH = 6.0
ARENA_HALF_HEIGHT = 3.5
MOVE_SPEED = 4.0
FIGHTER_DISTANCE = 0.64
MAX_HP = 100
ATTACK_COOLDOWN = 0.55
ATTACK_RANGE = 1.35
ATTACK_DAMAGE = 20
MAX_MANA = 100
MANA_REGEN = 8
SKILL_LOCK = 0.30
# Q: Cầu Lửa, E: Lướt Băng, R: Hồi Phục, F: Hộ Thuẫn.
SKILL_COSTS = (18, 24, 28, 22)
SKILL_COOLDOWNS = (3.0, 5.0, 9.0, 7.0)
FIREBALL_SPEED = 9.0
FIREBALL_RANGE = 6.5
FIREBALL_DAMAGE = 27
DASH_RANGE = 2.8
DASH_DAMAGE = 16
HEAL_AMOUNT = 22
SHIELD_SECONDS = 2.0


class RequestError(Exception):
    def __init__(self, status, code, message):
        super().__init__(message)
        self.status = status
        self.code = code


def password_hash(password, salt):
    return hashlib.pbkdf2_hmac("sha256", password, salt, PASSWORD_ITERATIONS)


class AccountStore:
    def __init__(self, database):
        database.parent.mkdir(parents=True, exist_ok=True)
        self.database = database
        with closing(sqlite3.connect(database)) as connection, connection:
            connection.execute("""
                CREATE TABLE IF NOT EXISTS accounts (
                    key TEXT PRIMARY KEY,
                    username TEXT NOT NULL,
                    salt BLOB NOT NULL,
                    digest BLOB NOT NULL
                )
            """)
            connection.execute("""
                CREATE TABLE IF NOT EXISTS metadata (
                    name TEXT PRIMARY KEY,
                    value TEXT NOT NULL
                )
            """)
            connection.execute("INSERT OR IGNORE INTO metadata VALUES ('server_id', ?)",
                               (secrets.token_hex(12),))
            self.server_id = connection.execute("SELECT value FROM metadata WHERE name = 'server_id'").fetchone()[0]

    def register(self, username, password):
        salt = secrets.token_bytes(16)
        digest = password_hash(password, salt)
        try:
            with closing(sqlite3.connect(self.database)) as connection, connection:
                connection.execute("INSERT INTO accounts VALUES (?, ?, ?, ?)",
                                   (username.lower(), username, salt, digest))
        except sqlite3.IntegrityError as error:
            raise RequestError(409, "username_taken", "Tên tài khoản đã được dùng.") from error
        return username

    def login(self, username, password):
        with closing(sqlite3.connect(self.database)) as connection:
            row = connection.execute("SELECT username, salt, digest FROM accounts WHERE key = ?",
                                     (username.lower(),)).fetchone()

        name, salt, digest = row or (None, bytes(16), bytes(32))
        matches = hmac.compare_digest(password_hash(password, salt), digest)
        if not matches or name is None:
            raise RequestError(401, "invalid_login", "Tên tài khoản hoặc mật khẩu không đúng.")
        return name


@dataclass
class Session:
    username: str
    token: str
    created: float
    last_seen: float
    in_lobby: bool = False
    lobby_pose: dict | None = None
    lobby_pose_expires: float = 0.0


@dataclass
class Invitation:
    id: str
    sender: str
    target: str
    expires: float


@dataclass
class Fireball:
    x: float
    y: float
    dx: float
    dy: float
    remaining: float = FIREBALL_RANGE

    def snapshot(self):
        return {"active": True, "x": self.x, "y": self.y}


@dataclass
class Fighter:
    username: str
    x: float
    facing_x: float
    y: float = 0.0
    facing_y: float = 0.0
    hp: int = MAX_HP
    attack_seq: int = 0
    next_attack: float = 0.0
    input_x: float = 0.0
    input_y: float = 0.0
    input_expires: float = 0.0
    wants_attack: bool = False
    mana: float = MAX_MANA
    wants_skill: int = 0
    skill_seq: int = 0
    last_skill: int = 0
    skill_origin_x: float = 0.0
    skill_origin_y: float = 0.0
    next_skill: float = 0.0
    skill_ready_at: list = field(default_factory=lambda: [0.0] * len(SKILL_COSTS))
    shield_until: float = 0.0
    fireball: Fireball | None = None
    impact_seq: int = 0
    impact_x: float = 0.0
    impact_y: float = 0.0

    def move(self, now, delta):
        if now >= self.input_expires or (self.input_x == 0 and self.input_y == 0):
            return
        magnitude = math.hypot(self.input_x, self.input_y)
        self.facing_x = self.input_x / magnitude
        self.facing_y = self.input_y / magnitude
        self.x += self.input_x * MOVE_SPEED * delta
        self.y += self.input_y * MOVE_SPEED * delta
        self.clamp_position()

    def clamp_position(self):
        self.x = min(ARENA_HALF_WIDTH, max(-ARENA_HALF_WIDTH, self.x))
        self.y = min(ARENA_HALF_HEIGHT, max(-ARENA_HALF_HEIGHT, self.y))

    def attack_hits(self, opponent, now):
        attack_ready = self.wants_attack and now < self.input_expires and now >= self.next_attack
        self.wants_attack = False
        if not attack_ready:
            return False
        self.attack_seq += 1
        self.next_attack = now + ATTACK_COOLDOWN
        x = opponent.x - self.x
        y = opponent.y - self.y
        distance = math.hypot(x, y)
        return distance <= ATTACK_RANGE and x * self.facing_x + y * self.facing_y >= distance * 0.35

    def cast(self, opponent, now):
        skill, self.wants_skill = self.wants_skill, 0
        if not skill or now >= self.input_expires or now < self.next_skill:
            return 0
        slot = skill - 1
        if now < self.skill_ready_at[slot] or self.mana < SKILL_COSTS[slot]:
            return 0
        if skill == 3 and self.hp == MAX_HP:
            return 0

        self.mana -= SKILL_COSTS[slot]
        self.skill_ready_at[slot] = now + SKILL_COOLDOWNS[slot]
        self.next_skill = now + SKILL_LOCK
        self.next_attack = max(self.next_attack, self.next_skill)
        self.skill_seq += 1
        self.last_skill = skill
        self.skill_origin_x, self.skill_origin_y = self.x, self.y
        if skill == 1:
            self.fireball = Fireball(self.x, self.y, self.facing_x, self.facing_y)
        elif skill == 2:
            return self.dash(opponent)
        elif skill == 3:
            self.hp = min(MAX_HP, self.hp + HEAL_AMOUNT)
        else:
            self.shield_until = now + SHIELD_SECONDS
        return 0

    def dash(self, opponent):
        dx, dy = self.facing_x, self.facing_y
        end_x = clamp(self.x + dx * DASH_RANGE, ARENA_HALF_WIDTH)
        end_y = clamp(self.y + dy * DASH_RANGE, ARENA_HALF_HEIGHT)
        progress = (opponent.x - self.x) * dx + (opponent.y - self.y) * dy
        hit = progress >= 0 and segment_distance_squared(
            self.x, self.y, end_x, end_y, opponent.x, opponent.y) <= FIGHTER_DISTANCE ** 2
        if hit:
            travel = min(max(0, progress - FIGHTER_DISTANCE), math.hypot(end_x - self.x, end_y - self.y))
            self.x = clamp(self.x + dx * travel, ARENA_HALF_WIDTH)
            self.y = clamp(self.y + dy * travel, ARENA_HALF_HEIGHT)
        else:
            self.x, self.y = end_x, end_y
        return DASH_DAMAGE if hit else 0

    def advance_fireball(self, opponent, delta):
        fireball = self.fireball
        if fireball is None:
            return 0
        step = min(fireball.remaining, FIREBALL_SPEED * delta)
        x, y = fireball.x + fireball.dx * step, fireball.y + fireball.dy * step
        hit = segment_distance_squared(fireball.x, fireball.y, x, y, opponent.x, opponent.y) <= 0.52 ** 2
        if hit:
            self.impact_seq += 1
            self.impact_x, self.impact_y = opponent.x, opponent.y
        fireball.remaining -= step
        if hit or fireball.remaining <= 0 or abs(x) > ARENA_HALF_WIDTH or abs(y) > ARENA_HALF_HEIGHT:
            self.fireball = None
        else:
            fireball.x, fireball.y = x, y
        return FIREBALL_DAMAGE if hit else 0

    def take_damage(self, damage, now):
        self.hp = max(0, self.hp - (damage // 2 if now < self.shield_until else damage))

    def snapshot(self, now):
        return {"username": self.username, "x": self.x, "y": self.y, "hp": self.hp,
                "maxHp": MAX_HP, "facingX": self.facing_x, "facingY": self.facing_y,
                "attackSeq": self.attack_seq, "mana": self.mana, "maxMana": MAX_MANA,
                "skillSeq": self.skill_seq, "lastSkill": self.last_skill,
                "skillOriginX": self.skill_origin_x, "skillOriginY": self.skill_origin_y,
                "shieldRemaining": max(0.0, self.shield_until - now),
                "cooldowns": [max(0.0, max(self.next_skill, ready) - now) for ready in self.skill_ready_at],
                "fireball": self.fireball.snapshot() if self.fireball else None,
                "impactSeq": self.impact_seq, "impactX": self.impact_x, "impactY": self.impact_y}


@dataclass
class Arena:
    id: str
    fighters: dict
    joined: set = field(init=False)
    ready: set = field(default_factory=set)
    skill_clients: set = field(default_factory=set)
    finished: float | None = None
    winner: str = ""
    reason: str = ""

    def __post_init__(self):
        self.joined = set(self.fighters)

    @property
    def started(self):
        return len(self.ready) == len(self.fighters)

    @property
    def skills_enabled(self):
        return len(self.skill_clients) == len(self.fighters)

    def finish(self, now, winner_key, reason):
        self.finished = now
        self.winner = self.fighters[winner_key].username if winner_key else ""
        self.reason = reason

    def opponent_of(self, key):
        return next(other for other in self.fighters if other != key)

    def snapshot(self, key, now):
        return {"id": self.id, "status": "active" if self.finished is None else "finished", "started": self.started,
                "winner": self.winner, "reason": self.reason, "manaCosts": SKILL_COSTS if self.skills_enabled else [],
                "you": self.fighters[key].snapshot(now), "opponent": self.fighters[self.opponent_of(key)].snapshot(now)}

    def tick(self, now, delta):
        (first_key, first), (second_key, second) = self.fighters.items()
        previous_x, previous_y = second.x - first.x, second.y - first.y
        first.move(now, delta)
        second.move(now, delta)
        first.mana = min(MAX_MANA, first.mana + MANA_REGEN * delta)
        second.mana = min(MAX_MANA, second.mana + MANA_REGEN * delta)
        first_dash_damage = first.cast(second, now)
        second_dash_damage = second.cast(first, now)
        x, y = second.x - first.x, second.y - first.y
        distance = math.hypot(x, y)
        if distance < FIGHTER_DISTANCE:
            # Preserve their previous side when both reach the same point.
            if distance < 0.00001 or x * previous_x + y * previous_y < 0:
                previous_length = math.hypot(previous_x, previous_y)
                normal_x, normal_y = ((previous_x / previous_length, previous_y / previous_length)
                                      if previous_length > 0 else (1.0, 0.0))
            else:
                normal_x, normal_y = x / distance, y / distance
            center_x, center_y = (first.x + second.x) / 2, (first.y + second.y) / 2
            half_gap_x, half_gap_y = normal_x * FIGHTER_DISTANCE / 2, normal_y * FIGHTER_DISTANCE / 2
            center_x = clamp(center_x, ARENA_HALF_WIDTH - abs(half_gap_x))
            center_y = clamp(center_y, ARENA_HALF_HEIGHT - abs(half_gap_y))
            first.x, first.y = center_x - half_gap_x, center_y - half_gap_y
            second.x, second.y = center_x + half_gap_x, center_y + half_gap_y

        first_damage = first_dash_damage + first.advance_fireball(second, delta)
        second_damage = second_dash_damage + second.advance_fireball(first, delta)
        if first.attack_hits(second, now):
            first_damage += ATTACK_DAMAGE
        if second.attack_hits(first, now):
            second_damage += ATTACK_DAMAGE
        first.take_damage(second_damage, now)
        second.take_damage(first_damage, now)
        if first.hp == 0 or second.hp == 0:
            winner = first_key if first.hp else second_key if second.hp else None
            self.finish(now, winner, "knockout")


def clamp(number, limit):
    return min(limit, max(-limit, number))


def segment_distance_squared(x, y, end_x, end_y, sample_x, sample_y):
    dx, dy = end_x - x, end_y - y
    distance_squared = dx * dx + dy * dy
    if distance_squared > 0:
        t = ((sample_x - x) * dx + (sample_y - y) * dy) / distance_squared
        t = max(0, min(1, t))
        x, y = x + t * dx, y + t * dy
    return (sample_x - x) ** 2 + (sample_y - y) ** 2


def valid_axis(value, limit=1):
    return type(value) in (float, int) and -limit <= value <= limit


def invalid_payload(message):
    return RequestError(400, "invalid_payload", message)


def parse_lobby_pose(value):
    if value is None:
        return None
    if not isinstance(value, dict):
        raise invalid_payload("Vị trí trong Trạm nghỉ không hợp lệ.")
    x, y, hero = value.get("x"), value.get("y"), value.get("hero")
    facing_x, facing_y = value.get("facingX"), value.get("facingY")
    moving = value.get("moving")
    if (not valid_axis(x, LOBBY_HALF_WIDTH) or not valid_axis(y, LOBBY_HALF_HEIGHT)
            or not isinstance(hero, str) or hero not in LOBBY_HEROES
            or not valid_axis(facing_x) or not valid_axis(facing_y) or type(moving) is not bool):
        raise invalid_payload("Vị trí trong Trạm nghỉ không hợp lệ.")
    return {"x": x, "y": y, "hero": hero, "facingX": facing_x, "facingY": facing_y, "moving": moving}


class OnlineGame:
    def __init__(self, database):
        self.accounts = AccountStore(database)
        self.lock = threading.Lock()
        self.sessions = {}
        self.tokens = {}
        self.invitations = {}
        self.arenas = {}
        self.membership = {}
        self.chat = deque(maxlen=CHAT_HISTORY)
        self.direct_threads = OrderedDict()
        self.chat_sequence = 0
        self.rate_limits = defaultdict(deque)
        self.last_rate_cleanup = 0.0
        self.last_tick = time.monotonic()

    def authenticate(self, route, body, address):
        now = time.monotonic()
        with self.lock:
            self.rate_limit((route, address), now, 8 if route == "register" else 20, 60)
        username = body.get("username", "")
        password = body.get("password", "")
        if not isinstance(username, str) or not USERNAME_PATTERN.fullmatch(username.strip()):
            raise invalid_payload("Tên tài khoản dài 3–24 ký tự, dùng chữ cái, số hoặc dấu gạch dưới.")
        if not isinstance(password, str) or not 8 <= len(password) <= 128:
            raise invalid_payload("Mật khẩu dài từ 8 đến 128 ký tự.")
        try:
            password_bytes = password.encode("utf-8")
        except UnicodeError as error:
            raise invalid_payload("Mật khẩu chứa ký tự không hợp lệ.") from error
        verify = self.accounts.register if route == "register" else self.accounts.login
        name = verify(username.strip(), password_bytes)
        key, token = name.lower(), secrets.token_urlsafe(32)
        with self.lock:
            previous = self.sessions.get(key)
            if previous is not None:
                self.tokens.pop(previous.token, None)
            now = time.monotonic()
            self.sessions[key] = Session(name, token, now, now)
            self.tokens[token] = key
        return {"username": name, "token": token}

    def request(self, route, body, token, address):
        if route in ("register", "login"):
            return self.authenticate(route, body, address)

        with self.lock:
            now = time.monotonic()
            key = self.tokens.get(token)
            session = self.sessions.get(key)
            if session is None or session.created + SESSION_TTL <= now:
                raise RequestError(401, "invalid_session", "Phiên đăng nhập hết hạn. Hãy đăng nhập lại.")
            session.last_seen = now
            if route == "state":
                return self.state(key, body, now)
            if route == "chat":
                self.add_chat(key, body, now)
            elif route == "challenge":
                self.challenge(key, body, now)
            elif route == "respond":
                self.respond(key, body, now)
            elif route == "logout":
                self.sign_out(key, now)
            elif route == "arena/input":
                return self.arena_input(key, body, now)
            elif route == "arena/leave":
                self.leave_arena(key, now, "forfeit")
            return {"ok": True}

    def lobby_ready(self, key, now):
        session = self.sessions.get(key)
        return (session is not None and session.in_lobby and session.last_seen + PRESENCE_TTL > now
                and key not in self.membership)

    def require_lobby(self, key, now):
        if not self.lobby_ready(key, now):
            raise RequestError(409, "lobby_required", "Hãy trở về sảnh để dùng tính năng này.")

    def rate_limit(self, key, now, count, seconds):
        attempts = self.rate_limits[key]
        while attempts and attempts[0] + seconds <= now:
            attempts.popleft()
        if len(attempts) >= count:
            raise RequestError(429, "too_many_requests", "Thao tác quá nhanh. Hãy thử lại sau.")
        attempts.append(now)

    def state(self, key, body, now):
        in_lobby = body.get("inLobby", False)
        after_chat = body.get("afterChat", 0)
        include_direct = body.get("includeDirect", False)
        if (type(in_lobby) is not bool or type(after_chat) is not int or after_chat < 0
                or type(include_direct) is not bool):
            raise invalid_payload("Thông tin kết nối sảnh không hợp lệ.")
        arena = self.membership.get(key)
        pose = parse_lobby_pose(body.get("lobbyPose")) if in_lobby and arena is None else None
        session = self.sessions[key]
        session.in_lobby = in_lobby
        session.lobby_pose = pose
        session.lobby_pose_expires = now + LOBBY_POSE_TTL if pose is not None else 0.0
        if not in_lobby:
            self.clear_invites(key)
        state = {"players": [], "lobbyPlayers": [], "chat": [], "incoming": [], "outgoing": [],
                 "serverId": self.accounts.server_id, "directChat": True,
                 "arena": arena.snapshot(key, now) if arena else None}
        if not self.lobby_ready(key, now):
            return state

        for name in sorted(self.sessions):
            if name == key or not self.lobby_ready(name, now):
                continue
            other = self.sessions[name]
            state["players"].append({"username": other.username})
            if pose is not None and other.lobby_pose is not None and other.lobby_pose_expires > now:
                state["lobbyPlayers"].append({"username": other.username, **other.lobby_pose})
        state["chat"] = [message for message in self.chat if message["id"] > after_chat]
        if include_direct:
            direct = [message for pair, messages in self.direct_threads.items() if key in pair
                      for message in messages if message["id"] > after_chat]
            direct.sort(key=lambda message: message["id"])
            state["chat"].extend(direct[-CHAT_HISTORY:])
            state["chat"].sort(key=lambda message: message["id"])
        for invite in self.invitations.values():
            if invite.expires <= now:
                continue
            if invite.target == key and self.lobby_ready(invite.sender, now):
                state["incoming"].append({"id": invite.id, "username": self.sessions[invite.sender].username})
            if invite.sender == key and self.lobby_ready(invite.target, now):
                state["outgoing"].append({"id": invite.id, "username": self.sessions[invite.target].username})
        return state

    def add_chat(self, key, body, now):
        self.require_lobby(key, now)
        text = body.get("text")
        target = body.get("target")
        if not isinstance(text, str):
            raise invalid_payload("Tin nhắn không hợp lệ.")
        text = " ".join(text.split())
        text = "".join(character for character in text
                       if not unicodedata.category(character).startswith("C") or character == "\u200d").strip()
        if not 1 <= len(text) <= 240:
            raise invalid_payload("Tin nhắn dài từ 1 đến 240 ký tự.")
        if target is not None and target != "":
            if not isinstance(target, str) or not USERNAME_PATTERN.fullmatch(target):
                raise invalid_payload("Tài khoản nhận tin nhắn không hợp lệ.")
            target = target.lower()
            if target == key or not self.lobby_ready(target, now):
                raise RequestError(409, "player_unavailable", "Người chơi này hiện không có mặt trong sảnh.")

        self.rate_limit(("chat", key), now, 5, 8)
        self.chat_sequence += 1
        message = {"id": self.chat_sequence, "username": self.sessions[key].username, "text": text}
        if target:
            pair = tuple(sorted((key, target)))
            messages = self.direct_threads.get(pair)
            if messages is None:
                messages = deque(maxlen=DIRECT_THREAD_HISTORY)
                self.direct_threads[pair] = messages
                if len(self.direct_threads) > DIRECT_THREAD_LIMIT:
                    self.direct_threads.popitem(last=False)
            else:
                self.direct_threads.move_to_end(pair)
            message["target"] = self.sessions[target].username
            messages.append(message)
        else:
            self.chat.append(message)

    def challenge(self, key, body, now):
        self.require_lobby(key, now)
        name = body.get("target")
        if not isinstance(name, str) or not USERNAME_PATTERN.fullmatch(name):
            raise invalid_payload("Tài khoản được thách đấu không hợp lệ.")
        target = name.lower()
        if target == key or not self.lobby_ready(target, now):
            raise RequestError(409, "player_unavailable", "Người chơi này hiện không thể nhận lời thách đấu.")
        for invite in self.invitations.values():
            if invite.expires <= now:
                continue
            if invite.sender == key:
                raise RequestError(409, "outgoing_pending", "Bạn đã gửi một lời thách đấu đang chờ phản hồi.")
            if invite.sender == target and invite.target == key:
                raise RequestError(409, "incoming_pending", "Người chơi này đã gửi lời thách đấu cho bạn.")
        self.rate_limit(("challenge", key), now, 6, 30)
        identity = secrets.token_hex(12)
        self.invitations[identity] = Invitation(identity, key, target, now + INVITE_TTL)

    def respond(self, key, body, now):
        self.require_lobby(key, now)
        identity, accept = body.get("id"), body.get("accept")
        if not isinstance(identity, str) or type(accept) is not bool:
            raise invalid_payload("Phản hồi lời thách đấu không hợp lệ.")
        invite = self.invitations.get(identity)
        if (invite is None or invite.target != key or invite.expires <= now
                or not self.lobby_ready(invite.sender, now)):
            raise RequestError(409, "invite_unavailable", "Lời thách đấu không còn hiệu lực.")
        del self.invitations[identity]
        if not accept:
            return
        sender = invite.sender
        self.clear_invites(key)
        self.clear_invites(sender)
        arena = Arena(secrets.token_hex(12), {sender: Fighter(self.sessions[sender].username, -3.0, 1.0),
                                             key: Fighter(self.sessions[key].username, 3.0, -1.0)})
        self.arenas[arena.id] = arena
        self.membership[sender] = self.membership[key] = arena
        # Re-enter the lobby only after the client reports the lobby scene again.
        self.sessions[key].in_lobby = self.sessions[sender].in_lobby = False
        self.sessions[key].lobby_pose = self.sessions[sender].lobby_pose = None

    def clear_invites(self, key):
        for identity, invite in list(self.invitations.items()):
            if key in (invite.sender, invite.target):
                del self.invitations[identity]

    def arena_input(self, key, body, now):
        arena = self.membership.get(key)
        if arena is None:
            raise RequestError(409, "arena_required", "Bạn chưa ở trong một trận thách đấu.")
        if arena.finished is None:
            x, y, attack = body.get("dx"), body.get("dy"), body.get("attack")
            skill = body.get("skill", 0)
            if (not valid_axis(x) or not valid_axis(y) or type(attack) is not bool
                    or type(skill) is not int or not 0 <= skill <= len(SKILL_COSTS)):
                raise invalid_payload("Điều khiển đấu trường không hợp lệ.")
            if arena.started:
                fighter = arena.fighters[key]
                magnitude = max(1.0, math.hypot(x, y))
                fighter.input_x, fighter.input_y = x / magnitude, y / magnitude
                fighter.wants_attack |= attack
                if arena.skills_enabled:
                    fighter.wants_skill = fighter.wants_skill or skill
                fighter.input_expires = now + INPUT_TTL
            else:
                arena.ready.add(key)
                if "skill" in body:
                    arena.skill_clients.add(key)
        return {"ok": True, "arena": arena.snapshot(key, now)}

    def leave_arena(self, key, now, reason):
        arena = self.membership.pop(key, None)
        if arena is None:
            return
        self.sessions[key].in_lobby = False
        arena.joined.remove(key)
        if arena.finished is None:
            arena.finish(now, arena.opponent_of(key), reason)
        if not arena.joined:
            self.arenas.pop(arena.id, None)

    def sign_out(self, key, now):
        self.clear_invites(key)
        self.leave_arena(key, now, "disconnect")
        self.tokens.pop(self.sessions.pop(key).token, None)

    def tick(self):
        with self.lock:
            now = time.monotonic()
            delta = min(0.075, now - self.last_tick)
            self.last_tick = now
            for identity, invitation in list(self.invitations.items()):
                if (invitation.expires <= now or not self.lobby_ready(invitation.sender, now)
                        or not self.lobby_ready(invitation.target, now)):
                    del self.invitations[identity]

            for arena in list(self.arenas.values()):
                if arena.finished is not None:
                    if arena.finished + RESULT_TTL <= now:
                        for key in list(arena.joined):
                            self.leave_arena(key, now, "disconnect")
                    continue
                present = [key for key in arena.joined if self.sessions[key].last_seen + PRESENCE_TTL > now]
                if len(present) < 2:
                    arena.finish(now, present[0] if present else None, "disconnect")
                    for key in arena.joined.difference(present):
                        self.leave_arena(key, now, "disconnect")
                elif arena.started:
                    arena.tick(now, delta)

            if self.last_rate_cleanup + 60 <= now:
                self.last_rate_cleanup = now
                for key, attempts in list(self.rate_limits.items()):
                    if not attempts or attempts[-1] + 60 <= now:
                        del self.rate_limits[key]
                for key, session in list(self.sessions.items()):
                    if session.created + SESSION_TTL <= now:
                        self.sign_out(key, now)
                    elif session.lobby_pose is not None and session.lobby_pose_expires <= now:
                        session.lobby_pose = None


class GameRequestHandler(BaseHTTPRequestHandler):
    routes = {"register", "login", "logout", "state", "chat", "challenge", "respond",
              "arena/input", "arena/leave"}

    def log_message(self, format, *args):
        # Requests can contain private chat or credentials. Log server errors only.
        pass

    def do_GET(self):
        if self.path in ("/health", "/healthz"):
            self.write_json(200, {"ok": True, "serverId": self.server.game.accounts.server_id, "directChat": True})
        else:
            self.write_json(404, {"code": "not_found", "error": "Không tìm thấy chức năng."})

    def do_POST(self):
        try:
            if not self.path.startswith("/v1/") or self.path[4:] not in self.routes:
                raise RequestError(404, "not_found", "Không tìm thấy chức năng.")
            body = self.read_json()
            auth = self.headers.get("Authorization", "")
            scheme, _, token = auth.partition(" ")
            result = self.server.game.request(self.path[4:], body,
                                              token if scheme.lower() == "bearer" else "",
                                              self.client_address[0])
            self.write_json(200, result)
        except RequestError as error:
            self.write_json(error.status, {"code": error.code, "error": str(error)})
        except (ConnectionError, TimeoutError, ssl.SSLError):
            return
        except (sqlite3.Error, OSError) as error:
            print(type(error).__name__, "while processing a multiplayer request", flush=True)
            self.write_json(500, {"code": "server_error", "error": "Máy chủ đang gặp sự cố."})

    def read_json(self):
        if self.headers.get_content_type() != "application/json":
            raise RequestError(415, "json_required", "Máy chủ cần dữ liệu JSON.")
        try:
            length = int(self.headers.get("Content-Length", "0"))
        except ValueError as error:
            raise invalid_payload("Dữ liệu yêu cầu bị lỗi.") from error
        if length == 0:
            return {}
        if not 0 < length <= MAX_BODY:
            raise RequestError(413, "body_too_large", "Dữ liệu gửi đi quá lớn.")
        try:
            data = json.loads(self.rfile.read(length).decode("utf-8"))
        except (UnicodeError, ValueError, RecursionError) as error:
            raise invalid_payload("Dữ liệu JSON không hợp lệ.") from error
        if not isinstance(data, dict):
            raise invalid_payload("Dữ liệu JSON không hợp lệ.")
        return data

    def write_json(self, status, payload):
        data = json.dumps(payload, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
        try:
            self.send_response(status)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(data)))
            self.send_header("Cache-Control", "no-store")
            self.end_headers()
            self.wfile.write(data)
        except (ConnectionError, TimeoutError, ssl.SSLError):
            return


class OnlineServer(ThreadingHTTPServer):
    request_queue_size = 64

    def __init__(self, address, database, tls=None):
        self.game = OnlineGame(database)
        self.tls = tls
        self.request_slots = threading.BoundedSemaphore(48)
        super().__init__(address, GameRequestHandler)
        self.stopping = threading.Event()
        self.ticker = threading.Thread(target=self.tick, daemon=True)
        self.ticker.start()

    def get_request(self):
        connection, address = super().get_request()
        connection.settimeout(5)
        if self.tls:
            connection = self.tls.wrap_socket(connection, server_side=True, do_handshake_on_connect=False)
        return connection, address

    def process_request(self, request, client_address):
        if not self.request_slots.acquire(blocking=False):
            self.shutdown_request(request)
            return
        try:
            super().process_request(request, client_address)
        except BaseException:
            self.request_slots.release()
            raise

    def process_request_thread(self, request, client_address):
        try:
            super().process_request_thread(request, client_address)
        finally:
            self.request_slots.release()

    def tick(self):
        while not self.stopping.wait(TICK_SECONDS):
            self.game.tick()

    def server_close(self):
        self.stopping.set()
        self.ticker.join()
        super().server_close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", default=8765, type=int)
    parser.add_argument("--db", type=Path, default=Path(__file__).resolve().parent / "data" / "accounts.sqlite3")
    parser.add_argument("--certfile", type=Path)
    parser.add_argument("--keyfile", type=Path)
    options = parser.parse_args()
    if bool(options.certfile) != bool(options.keyfile):
        parser.error("Use --certfile and --keyfile together.")
    tls = None
    if options.certfile:
        tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        tls.minimum_version = ssl.TLSVersion.TLSv1_2
        tls.load_cert_chain(options.certfile, options.keyfile)
    with OnlineServer((options.host, options.port), options.db, tls) as server:
        print(f"Multiplayer listening on {'https' if tls else 'http'}://{options.host}:{server.server_port}", flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
