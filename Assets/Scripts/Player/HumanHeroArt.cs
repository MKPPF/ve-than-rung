using UnityEngine;

namespace TopDownGame.Player
{
    /// <summary>Uses the same ground anchor for the hero gallery, walking, and combat poses.</summary>
    internal sealed class HumanHeroArt
    {
        private const int CellSize = 128;
        private const int WalkFrames = 16;
        private const int Directions = 3;
        private const int StrideLevels = 4;
        private const int WalkIdleRow = StrideLevels * Directions;
        private const int ActionFrames = 4;
        private const int NormalAttackRow = 4;
        private const int FootBaseline = 110;
        private const float OnFootPixelsPerUnit = 72f;
        private const float MountedPixelsPerUnit = 66f;
        // Forest Warrior's planted boot is this far below the gameplay origin.
        private const float PlantedFootOffset = 0.758f;
        internal const float CrossbowMuzzleLocalY = (FootBaseline - 78f) / OnFootPixelsPerUnit - PlantedFootOffset;

        private static readonly HumanHeroArt[] Cache = new HumanHeroArt[(int)HeroCharacterId.AnDuongVuong + 1];
        private static HumanHeroArt mountedArt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            // With domain reload disabled, these wrappers can outlive the native sprites.
            System.Array.Clear(Cache, 0, Cache.Length);
            mountedArt = null;
        }

        private readonly Sprite[,] walk;
        private readonly Sprite[] walkIdle;
        private readonly Sprite[,] actions;
        private readonly Sprite[,] verticalActions;
        private readonly Sprite[,] mountedFrames;
        public Sprite Portrait => walkIdle?[0];

        private HumanHeroArt(Texture2D walkAtlas, Texture2D actionAtlas, Texture2D verticalAtlas)
        {
            walk = SliceAtlas(walkAtlas, WalkFrames, WalkIdleRow, OnFootPixelsPerUnit);
            walkIdle = new Sprite[Directions];
            for (int direction = 0; direction < Directions; direction++)
            {
                walkIdle[direction] = CreateFrame(walkAtlas, WalkIdleRow, direction, OnFootPixelsPerUnit,
                    $"{walkAtlas.name}_Idle_{direction}");
            }
            actions = SliceAtlas(actionAtlas, ActionFrames, NormalAttackRow + 1, OnFootPixelsPerUnit);
            verticalActions = SliceAtlas(verticalAtlas, ActionFrames, NormalAttackRow + 1, OnFootPixelsPerUnit);
        }

        private HumanHeroArt(Sprite[,] mountedFrames)
        {
            this.mountedFrames = mountedFrames;
        }

        public static HumanHeroArt Get(HeroCharacterId hero)
        {
            int index = (int)hero;
            // Forest Warrior uses the original sprites serialized on the player prefab.
            if (hero == HeroCharacterId.ForestWarrior || !ThanhGiongHeroController.IsSupportedHero(hero))
                return null;
            HumanHeroArt cached = Cache[index];
            if (cached != null && IsLive(cached.Portrait))
                return cached;

            Texture2D walkAtlas = LoadAtlas(hero + "ChibiWalk", WalkFrames, WalkIdleRow + 1);
            if (walkAtlas == null)
                return null;

            Texture2D actionAtlas = LoadAtlas(hero + "ChibiAction", ActionFrames, NormalAttackRow + 1);
            Texture2D verticalAtlas = LoadAtlas(hero + "ChibiVertical", ActionFrames, NormalAttackRow + 1);
            return Cache[index] = new HumanHeroArt(walkAtlas, actionAtlas, verticalAtlas);
        }

        public static HumanHeroArt Mounted()
        {
            if (mountedArt != null && IsLive(mountedArt.mountedFrames[0, 0]))
                return mountedArt;

            Texture2D atlas = LoadAtlas("ThanhGiongChibiMounted", ActionFrames, Directions * 2);
            return atlas != null
                ? mountedArt = new HumanHeroArt(SliceAtlas(atlas, ActionFrames, Directions * 2, MountedPixelsPerUnit))
                : null;
        }

        private static bool IsLive(Sprite sprite) => sprite != null && sprite.texture != null;

        private static Texture2D LoadAtlas(string name, int columns, int rows)
        {
            Texture2D texture = Resources.Load<Texture2D>("HumanHeroes/" + name);
            return texture != null && texture.width == CellSize * columns && texture.height == CellSize * rows
                ? texture : null;
        }

        private static Sprite[,] SliceAtlas(Texture2D texture, int columns, int rows, float pixelsPerUnit)
        {
            if (texture == null)
                return null;

            var sprites = new Sprite[rows, columns];
            for (int row = 0; row < rows; row++)
            {
                for (int frame = 0; frame < columns; frame++)
                {
                    sprites[row, frame] = CreateFrame(texture, row, frame, pixelsPerUnit,
                        $"{texture.name}_{row}_{frame}");
                }
            }
            return sprites;
        }

        private static Sprite CreateFrame(Texture2D texture, int row, int frame, float pixelsPerUnit, string name)
        {
            Rect rect = new Rect(frame * CellSize, texture.height - (row + 1) * CellSize, CellSize, CellSize);
            float pivotY = (CellSize - FootBaseline + PlantedFootOffset * pixelsPerUnit) / CellSize;
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, pivotY), pixelsPerUnit,
                0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        public Sprite Locomotion(Vector2 facing, float gaitPhase, bool moving, out bool mirror)
        {
            if (mountedFrames == null)
                return Walk(facing, gaitPhase, moving ? 1f : 0f, out mirror);

            int direction = DirectionRow(facing, out mirror);
            int frame = moving ? FrameIndex(gaitPhase, ActionFrames) : 0;
            return mountedFrames[direction, frame];
        }

        internal Sprite Walk(Vector2 facing, float phase, float stride, out bool mirror)
        {
            int direction = DirectionRow(facing, out mirror);
            int level = Mathf.RoundToInt(Mathf.Clamp01(stride) * StrideLevels);
            if (level == 0)
                return walkIdle[direction];

            return walk[(level - 1) * Directions + direction, FrameIndex(phase, WalkFrames)];
        }

        private static int FrameIndex(float phase, int frames)
            => Mathf.FloorToInt(Mathf.Repeat(phase, 1f) * frames) % frames;

        private static int DirectionRow(Vector2 facing, out bool mirror)
        {
            float horizontal = Mathf.Abs(facing.x);
            bool side = horizontal > 0.001f && horizontal >= Mathf.Abs(facing.y);
            mirror = side && facing.x < 0f;
            return side ? 1 : facing.y > 0f ? 2 : 0;
        }

        public Sprite Action(Vector2 facing, int phase, bool signature, out bool mirror,
            HeroTechnique technique = HeroTechnique.Default)
        {
            int direction = DirectionRow(facing, out mirror);
            if (mountedFrames != null)
            {
                int actionRow = direction switch
                {
                    0 => 4,
                    1 => 3,
                    _ => 5
                };
                return mountedFrames[actionRow, phase];
            }

            int row = technique switch
            {
                HeroTechnique.Default when signature => 0,
                HeroTechnique.Default => NormalAttackRow,
                _ => Mathf.Clamp((int)technique - 1, 0, NormalAttackRow - 1)
            };

            if (direction == 1)
                return actions?[row, phase] ?? walkIdle[direction];

            if (phase is 1 or 2 && verticalActions != null)
                return verticalActions[row, (direction == 2 ? 2 : 0) + phase - 1];

            return walkIdle[direction];
        }
    }
}
