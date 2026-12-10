using System;

namespace TopDownGame.Online
{
    [Serializable]
    public sealed class OnlineState
    {
        public string serverId;
        public bool directChat;
        public OnlinePlayer[] players;
        public OnlineLobbyPlayer[] lobbyPlayers;
        public OnlineMessage[] chat;
        public OnlineInvite[] incoming;
        public OnlineInvite[] outgoing;
        public OnlineArenaState arena;

        internal OnlineState WithArrays()
        {
            players ??= Array.Empty<OnlinePlayer>();
            lobbyPlayers ??= Array.Empty<OnlineLobbyPlayer>();
            chat ??= Array.Empty<OnlineMessage>();
            incoming ??= Array.Empty<OnlineInvite>();
            outgoing ??= Array.Empty<OnlineInvite>();
            return this;
        }
    }

    [Serializable]
    public sealed class OnlinePlayer
    {
        public string username;
    }

    [Serializable]
    public class OnlineLobbyPose
    {
        public float x;
        public float y;
        public string hero;
        public float facingX;
        public float facingY;
        public bool moving;
    }

    [Serializable]
    public sealed class OnlineLobbyPlayer : OnlineLobbyPose
    {
        public string username;
    }

    [Serializable]
    public sealed class OnlineMessage
    {
        public long id;
        public string username;
        public string text;
        public string target;
    }

    [Serializable]
    public sealed class OnlineInvite
    {
        public string id;
        public string username;
    }

    [Serializable]
    public sealed class OnlineArenaState
    {
        public string id;
        public string status;
        public bool started;
        public string winner;
        public string reason;
        public int[] manaCosts;
        public OnlineFighter you;
        public OnlineFighter opponent;
    }

    [Serializable]
    public sealed class OnlineFighter
    {
        public string username;
        public float x;
        public float y;
        public float facingX;
        public float facingY;
        public int hp;
        public int maxHp;
        public int attackSeq;
        public float mana;
        public int maxMana;
        public int skillSeq;
        public ArenaSkill lastSkill;
        public float skillOriginX;
        public float skillOriginY;
        public float shieldRemaining;
        public float[] cooldowns;
        public OnlineFireball fireball;
        public int impactSeq;
        public float impactX;
        public float impactY;
    }

    public enum ArenaSkill { None, Fireball, IceDash, Heal, Shield }

    [Serializable]
    public sealed class OnlineFireball
    {
        // JsonUtility can deserialize a null nested object as a default instance.
        public bool active;
        public float x;
        public float y;
    }
}
