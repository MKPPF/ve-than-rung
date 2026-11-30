using System;
using UnityEngine;

namespace TopDownGame.Player
{
    public enum KoalaokePose
    {
        Locomotion = 0,
        MicSlapOmni = 1,
        SingSoundWave = 2,
        TeleportBlitz = 3
    }

    /// <summary>
    /// Generates and caches runtime sprites for the playable Koalaoke hero:
    /// Tall, broad-shouldered, athletic ("perfect BMI" strong physique) Australian pink koala singer
    /// wearing a crisp white & navy sailor uniform and cap, cute pink cheek band-aid, fluffy pink ears
    /// with golden inner fluff, glossy black koala nose, and wielding a sparkling crystal Microphone.
    /// </summary>
    public static class KoalaokeVisualFactory
    {
        private static Sprite[][] poseFrames;
        private static Sprite microphoneSprite;
        private static Sprite soundWaveSprite;
        private static Sprite miniKoalaSprite;
        private static Sprite musicAuraRingSprite;
        private static Sprite portraitSprite;
        private static readonly Sprite[] skillIcons = new Sprite[4];

        // Koalaoke signature palette
        private static readonly Color OutlineDark = new Color(0.12f, 0.07f, 0.13f, 1f);
        private static readonly Color FurPinkLight = new Color(1.00f, 0.66f, 0.83f, 1f);
        private static readonly Color FurPinkMid = new Color(0.97f, 0.49f, 0.72f, 1f);
        private static readonly Color FurPinkDeep = new Color(0.90f, 0.28f, 0.57f, 1f);
        private static readonly Color EarInnerGold = new Color(1.00f, 0.80f, 0.18f, 1f);
        private static readonly Color SnoutWhite = new Color(0.98f, 0.97f, 0.99f, 1f);
        private static readonly Color NoseBlack = new Color(0.10f, 0.10f, 0.13f, 1f);
        private static readonly Color BandAidPink = new Color(1.00f, 0.76f, 0.87f, 1f);

        // Crisp Sailor Uniform palette
        private static readonly Color SailorWhite = new Color(0.96f, 0.98f, 1.00f, 1f);
        private static readonly Color SailorMid = new Color(0.89f, 0.92f, 0.97f, 1f);
        private static readonly Color SailorShadow = new Color(0.77f, 0.82f, 0.90f, 1f);
        private static readonly Color SailorNavy = new Color(0.11f, 0.19f, 0.36f, 1f);
        private static readonly Color SailorNavyLight = new Color(0.20f, 0.32f, 0.56f, 1f);

        // Sparkling Microphone & VFX colors
        private static readonly Color MicSilver = new Color(0.90f, 0.95f, 1.00f, 1f);
        private static readonly Color MicHandleDark = new Color(0.20f, 0.22f, 0.29f, 1f);
        private static readonly Color SonicCyan = new Color(0.28f, 0.93f, 1.00f, 1f);
        private static readonly Color SonicPink = new Color(1.00f, 0.36f, 0.76f, 1f);
        private static readonly Color StarGold = new Color(1.00f, 0.88f, 0.28f, 1f);

        private static bool IsValidSprite(Sprite s)
        {
            return s != null && s.texture != null;
        }

        private static bool IsValidPoseMatrix(Sprite[][] matrix)
        {
            if (matrix == null || matrix.Length != 4)
            {
                return false;
            }

            for (int p = 0; p < matrix.Length; p++)
            {
                if (matrix[p] == null || matrix[p].Length != 4)
                {
                    return false;
                }

                for (int f = 0; f < 4; f++)
                {
                    if (!IsValidSprite(matrix[p][f]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public static Sprite GetHeroSprite(int strideFrame, KoalaokePose pose = KoalaokePose.Locomotion)
        {
            EnsureCharacterSprites();
            int poseIdx = Mathf.Clamp((int)pose, 0, 3);
            int frameIdx = Mathf.Abs(strideFrame) % 4;
            return poseFrames[poseIdx][frameIdx];
        }

        public static Sprite GetMicrophoneSprite()
        {
            if (!IsValidSprite(microphoneSprite))
            {
                microphoneSprite = BuildMicrophoneSprite();
            }

            return microphoneSprite;
        }

        public static Sprite GetSoundWaveSprite()
        {
            if (!IsValidSprite(soundWaveSprite))
            {
                soundWaveSprite = BuildSoundWaveSprite();
            }

            return soundWaveSprite;
        }

        public static Sprite GetMiniKoalaSprite()
        {
            if (!IsValidSprite(miniKoalaSprite))
            {
                miniKoalaSprite = BuildMiniKoalaSprite();
            }

            return miniKoalaSprite;
        }

        public static Sprite GetMusicAuraRingSprite()
        {
            if (!IsValidSprite(musicAuraRingSprite))
            {
                musicAuraRingSprite = BuildMusicAuraRingSprite();
            }

            return musicAuraRingSprite;
        }

        public static Sprite GetHeroPortraitSprite()
        {
            if (IsValidSprite(portraitSprite))
            {
                return portraitSprite;
            }

#if UNITY_EDITOR
            const string PortraitAssetPath = "Assets/Art/Generated/Characters/Koalaoke_Illustration.jpg";
            Texture2D editorTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(PortraitAssetPath);
            if (editorTex != null)
            {
                Sprite directSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(PortraitAssetPath);
                if (IsValidSprite(directSprite))
                {
                    portraitSprite = directSprite;
                    return portraitSprite;
                }

                portraitSprite = Sprite.Create(
                    editorTex,
                    new Rect(0f, 0f, editorTex.width, editorTex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                portraitSprite.name = "Koalaoke_Portrait_FromIllustration";
                return portraitSprite;
            }
#endif

            EnsureCharacterSprites();
            portraitSprite = poseFrames[(int)KoalaokePose.SingSoundWave][0];
            return portraitSprite;
        }

        public static Sprite GetSkillIcon(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 0, 3);
            if (!IsValidSprite(skillIcons[clamped]))
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!IsValidSprite(skillIcons[i]))
                    {
                        skillIcons[i] = BuildSkillIcon(i);
                    }
                }
            }

            return skillIcons[clamped];
        }

        private static void EnsureCharacterSprites()
        {
            if (IsValidPoseMatrix(poseFrames))
            {
                return;
            }

            poseFrames = new Sprite[4][];
            for (int p = 0; p < 4; p++)
            {
                poseFrames[p] = new Sprite[4];
                for (int f = 0; f < 4; f++)
                {
                    poseFrames[p][f] = BuildHeroFrame(f, (KoalaokePose)p);
                }
            }
        }

        /// <summary>
        /// Builds a tall, strong, athletic "perfect BMI" Koalaoke sprite on a 192x208 canvas:
        /// broad V-taper sailor chest & shoulders, connected muscular neck, sturdy tailored
        /// sailor trousers, thick muscular arms with navy-striped cuffs, and proportionate head.
        /// </summary>
        private static Sprite BuildHeroFrame(int stride, KoalaokePose pose)
        {
            const int width = 192;
            const int height = 208;
            Texture2D tex = CreateBlankTexture(width, height, "Koalaoke_Hero_" + pose + "_" + stride);
            Color[] pixels = new Color[width * height];

            float phase = stride * Mathf.PI * 0.5f;
            int bodyBob = pose == KoalaokePose.TeleportBlitz ? 4 : Mathf.RoundToInt(Mathf.Sin(phase) * 2.2f);
            int legSwing = pose == KoalaokePose.Locomotion ? Mathf.RoundToInt(Mathf.Cos(phase) * 6f) : 0;
            const int cx = 96;

            // 1. Musical Stage Aura under feet
            DrawEllipse(pixels, width, height, cx, 18, 42, 9, new Color(1.00f, 0.42f, 0.78f, 0.36f));
            DrawEllipse(pixels, width, height, cx, 18, 28, 5, new Color(0.28f, 0.93f, 1.00f, 0.46f));

            // 2. Tall, Sturdy, Athletic Sailor Trousers & Strong Legs (No thin gaps!)
            Vector2 leftHip = new Vector2(cx - 12, 74 + bodyBob);
            Vector2 leftKnee = new Vector2(cx - 14 - legSwing * 0.45f, 47 + bodyBob * 0.5f);
            Vector2 leftAnkle = new Vector2(cx - 15 - legSwing, 23);

            Vector2 rightHip = new Vector2(cx + 12, 74 + bodyBob);
            Vector2 rightKnee = new Vector2(cx + 14 + legSwing * 0.45f, 47 + bodyBob * 0.5f);
            Vector2 rightAnkle = new Vector2(cx + 15 + legSwing, 23);

            // Solid pelvis/hips bridge so trousers join seamlessly at the waist
            DrawOutlinedEllipse(pixels, width, height, cx, 75 + bodyBob, 22, 11, SailorWhite, SailorMid, OutlineDark);

            // Muscular, well-filled sailor trouser legs
            DrawSailorLimb(pixels, width, height, leftHip, leftKnee, leftAnkle, 10.8f, 9.6f, SailorMid, SailorShadow);
            DrawSailorLimb(pixels, width, height, rightHip, rightKnee, rightAnkle, 10.8f, 9.6f, SailorWhite, SailorMid);

            // Center trouser crease shadow for tailored depth
            DrawThickLine(pixels, width, height, new Vector2(cx, 66 + bodyBob), new Vector2(cx, 78 + bodyBob), 2.2f, SailorShadow);

            // Crisp double Navy stripes on trouser cuffs
            DrawCuffStripes(pixels, width, height, leftAnkle + new Vector2(0, 5), Vector2.right, 9.2f);
            DrawCuffStripes(pixels, width, height, rightAnkle + new Vector2(0, 5), Vector2.right, 9.2f);

            // Strong Pink Koala Paws / Feet with neat dark claws
            DrawFootPaw(pixels, width, height, new Vector2(leftAnkle.x - 1, leftAnkle.y - 4), FurPinkMid);
            DrawFootPaw(pixels, width, height, new Vector2(rightAnkle.x + 1, rightAnkle.y - 4), FurPinkLight);

            // 3. Connected Strong Pink Neck (eliminates any floating-head gap!)
            int torsoBottomY = 72 + bodyBob;
            int shoulderY = 122 + bodyBob;
            DrawOutlinedEllipse(pixels, width, height, cx, shoulderY + 6, 13, 12, FurPinkMid, FurPinkDeep, OutlineDark);

            // 4. Broad, Athletic V-Taper Sailor Jacket Torso (Perfect BMI: broad shoulders, trim athletic waist)
            Vector2 waistLeft = new Vector2(cx - 22, torsoBottomY);
            Vector2 waistRight = new Vector2(cx + 22, torsoBottomY);
            Vector2 shoulderLeft = new Vector2(cx - 30, shoulderY);
            Vector2 shoulderRight = new Vector2(cx + 30, shoulderY);

            // Outer dark outline of athletic V-taper jacket
            DrawQuad(pixels, width, height,
                waistLeft + new Vector2(-2.5f, -2.5f),
                waistRight + new Vector2(2.5f, -2.5f),
                shoulderRight + new Vector2(2.5f, 2.5f),
                shoulderLeft + new Vector2(-2.5f, 2.5f),
                OutlineDark);

            // Inner crisp white sailor jacket fill with subtle athletic side shading
            DrawQuad(pixels, width, height, waistLeft, waistRight, shoulderRight, shoulderLeft, SailorWhite);
            DrawQuad(pixels, width, height,
                waistLeft,
                new Vector2(cx - 12, torsoBottomY),
                new Vector2(cx - 16, shoulderY),
                shoulderLeft,
                SailorMid);

            // Broad rounded athletic deltoid shoulders
            DrawCircle(pixels, width, height, Mathf.RoundToInt(shoulderLeft.x + 3), shoulderY - 3, 10, OutlineDark);
            DrawCircle(pixels, width, height, Mathf.RoundToInt(shoulderRight.x - 3), shoulderY - 3, 10, OutlineDark);
            DrawCircle(pixels, width, height, Mathf.RoundToInt(shoulderLeft.x + 3), shoulderY - 3, 8, SailorWhite);
            DrawCircle(pixels, width, height, Mathf.RoundToInt(shoulderRight.x - 3), shoulderY - 3, 8, SailorWhite);

            // Subtle jacket hem line & center seam
            DrawThickLine(pixels, width, height, waistLeft + new Vector2(2, 1), waistRight + new Vector2(-2, 1), 2.0f, SailorShadow);
            DrawThickLine(pixels, width, height, new Vector2(cx, torsoBottomY + 2), new Vector2(cx, shoulderY - 22), 1.6f, SailorShadow);

            // Classic Broad Navy Sailor Collar with White Stripe Trim & Chest V-Neck
            DrawTriangle(pixels, width, height,
                new Vector2(cx - 24, shoulderY + 2),
                new Vector2(cx + 24, shoulderY + 2),
                new Vector2(cx, shoulderY - 24),
                OutlineDark);
            DrawTriangle(pixels, width, height,
                new Vector2(cx - 22, shoulderY + 1),
                new Vector2(cx + 22, shoulderY + 1),
                new Vector2(cx, shoulderY - 22),
                SailorNavy);
            // White inner stripe along sailor collar
            DrawThickLine(pixels, width, height, new Vector2(cx - 19, shoulderY), new Vector2(cx, shoulderY - 19), 1.5f, SailorWhite);
            DrawThickLine(pixels, width, height, new Vector2(cx + 19, shoulderY), new Vector2(cx, shoulderY - 19), 1.5f, SailorWhite);

            // Pink chest fur visible in V-neck
            DrawTriangle(pixels, width, height,
                new Vector2(cx - 11, shoulderY + 2),
                new Vector2(cx + 11, shoulderY + 2),
                new Vector2(cx, shoulderY - 11),
                FurPinkLight);

            // Navy Sailor Tie / Scarf hanging proudly down the chest
            DrawTriangle(pixels, width, height,
                new Vector2(cx - 5, shoulderY - 16),
                new Vector2(cx + 5, shoulderY - 16),
                new Vector2(cx, shoulderY - 38),
                SailorNavy);
            DrawThickLine(pixels, width, height, new Vector2(cx, shoulderY - 16), new Vector2(cx, shoulderY - 34), 2.0f, SailorNavyLight);

            // Left chest pocket double navy stripes
            DrawThickLine(pixels, width, height, new Vector2(cx + 8, shoulderY - 18), new Vector2(cx + 19, shoulderY - 18), 1.6f, SailorNavy);
            DrawThickLine(pixels, width, height, new Vector2(cx + 8, shoulderY - 21), new Vector2(cx + 19, shoulderY - 21), 1.6f, SailorNavy);

            // 5. Proportionate Expressive Pink Koala Head & Fluffy Ears (Connected cleanly to neck/collar)
            int headY = 149 + bodyBob;

            // Fluffy Deep-Pink Outer Ears with Warm Golden Inner Fluff
            DrawCircle(pixels, width, height, cx - 28, headY + 6, 17, OutlineDark);
            DrawCircle(pixels, width, height, cx - 28, headY + 6, 15, FurPinkDeep);
            DrawCircle(pixels, width, height, cx - 26, headY + 4, 8, EarInnerGold);

            DrawCircle(pixels, width, height, cx + 28, headY + 6, 17, OutlineDark);
            DrawCircle(pixels, width, height, cx + 28, headY + 6, 15, FurPinkDeep);
            DrawCircle(pixels, width, height, cx + 26, headY + 4, 8, EarInnerGold);

            // Main Koala Head
            DrawOutlinedEllipse(pixels, width, height, cx, headY, 24, 21, FurPinkLight, FurPinkMid, OutlineDark);

            // White Snout & Happy Singing Smile
            DrawEllipse(pixels, width, height, cx, headY - 7, 10, 8, SnoutWhite);
            int mouthRadius = pose == KoalaokePose.SingSoundWave ? 5 : 4;
            DrawEllipse(pixels, width, height, cx, headY - 10, mouthRadius, mouthRadius - 1, new Color(0.76f, 0.12f, 0.22f, 1f));
            DrawEllipse(pixels, width, height, cx, headY - 11, mouthRadius - 1, 2, new Color(1.00f, 0.46f, 0.56f, 1f));

            // Glossy Black Oval Koala Nose
            DrawEllipse(pixels, width, height, cx, headY - 1, 5, 7, NoseBlack);
            DrawCircle(pixels, width, height, cx - 2, headY + 2, 2, Color.white);

            // Expressive Eyes with White Sparkles & Confident Eyebrows
            DrawCircle(pixels, width, height, cx - 11, headY + 3, 4, OutlineDark);
            DrawCircle(pixels, width, height, cx + 11, headY + 3, 4, OutlineDark);
            DrawCircle(pixels, width, height, cx - 12, headY + 4, 1, Color.white);
            DrawCircle(pixels, width, height, cx + 10, headY + 4, 1, Color.white);
            DrawThickLine(pixels, width, height, new Vector2(cx - 15, headY + 10), new Vector2(cx - 8, headY + 11), 1.7f, OutlineDark);
            DrawThickLine(pixels, width, height, new Vector2(cx + 8, headY + 11), new Vector2(cx + 15, headY + 10), 1.7f, OutlineDark);

            // Signature Pink Cheek Band-Aid
            DrawBox(pixels, width, height, cx + 9, headY - 7, 9, 4, BandAidPink);
            DrawCircle(pixels, width, height, cx + 13, headY - 5, 1, FurPinkDeep);

            // Sailor Cap with Navy Band & Anchor Emblem on Top of Head
            int capY = headY + 20;
            DrawOutlinedEllipse(pixels, width, height, cx, capY + 1, 16, 8, SailorWhite, SailorMid, OutlineDark);
            DrawThickLine(pixels, width, height, new Vector2(cx - 13, capY - 3), new Vector2(cx + 13, capY - 3), 2.8f, SailorNavy);
            DrawThickLine(pixels, width, height, new Vector2(cx, capY - 1), new Vector2(cx, capY + 5), 1.5f, SailorNavy);
            DrawThickLine(pixels, width, height, new Vector2(cx - 3, capY + 2), new Vector2(cx + 3, capY + 2), 1.4f, SailorNavy);

            // 6. Strong Muscular Sailor-Sleeved Arms & Sparkling Microphone by Pose
            Vector2 leftShoulder = new Vector2(cx - 27, shoulderY - 4);
            Vector2 rightShoulder = new Vector2(cx + 27, shoulderY - 4);

            if (pose == KoalaokePose.Locomotion)
            {
                float armSwing = Mathf.Sin(phase) * 4f;
                Vector2 leftElbow = new Vector2(cx - 36, shoulderY - 20 - armSwing * 0.5f);
                Vector2 leftHand = new Vector2(cx - 34, shoulderY - 36 - armSwing);
                DrawSailorArmWithPaw(pixels, width, height, leftShoulder, leftElbow, leftHand);

                Vector2 rightElbow = new Vector2(cx + 36, shoulderY - 18 + armSwing * 0.4f);
                Vector2 rightHand = new Vector2(cx + 42, shoulderY - 10 + armSwing * 0.5f);
                DrawSailorArmWithPaw(pixels, width, height, rightShoulder, rightElbow, rightHand);
                DrawMicrophoneAt(pixels, width, height, rightHand, new Vector2(0.38f, 0.92f).normalized, 1.25f);
            }
            else if (pose == KoalaokePose.MicSlapOmni)
            {
                Vector2 leftElbow = new Vector2(cx - 39, shoulderY - 12);
                Vector2 leftHand = new Vector2(cx - 48, shoulderY - 6);
                DrawSailorArmWithPaw(pixels, width, height, leftShoulder, leftElbow, leftHand);

                Vector2 rightElbow = new Vector2(cx + 40, shoulderY - 6);
                Vector2 rightHand = new Vector2(cx + 54, shoulderY + 4);
                DrawSailorArmWithPaw(pixels, width, height, rightShoulder, rightElbow, rightHand);
                DrawMicrophoneAt(pixels, width, height, rightHand, new Vector2(0.95f, 0.30f).normalized, 1.45f);
            }
            else if (pose == KoalaokePose.SingSoundWave)
            {
                Vector2 leftElbow = new Vector2(cx - 38, shoulderY + 2);
                Vector2 leftHand = new Vector2(cx - 44, shoulderY + 18);
                DrawSailorArmWithPaw(pixels, width, height, leftShoulder, leftElbow, leftHand);

                Vector2 rightElbow = new Vector2(cx + 34, shoulderY - 4);
                Vector2 micHand = new Vector2(cx + 10, headY - 13);
                DrawSailorArmWithPaw(pixels, width, height, rightShoulder, rightElbow, micHand);
                DrawMicrophoneAt(pixels, width, height, micHand, new Vector2(-0.55f, 0.83f).normalized, 1.2f);
            }
            else if (pose == KoalaokePose.TeleportBlitz)
            {
                // Dynamic lightning-fast guerrilla teleport strike stance!
                DrawEllipse(pixels, width, height, cx, 92 + bodyBob, 52, 62, new Color(0.28f, 0.93f, 1.00f, 0.18f));

                Vector2 leftElbow = new Vector2(cx - 38, shoulderY + 8);
                Vector2 leftHand = new Vector2(cx - 46, shoulderY + 26);
                DrawSailorArmWithPaw(pixels, width, height, leftShoulder, leftElbow, leftHand);

                Vector2 rightElbow = new Vector2(cx + 38, shoulderY + 10);
                Vector2 rightHand = new Vector2(cx + 48, shoulderY + 28);
                DrawSailorArmWithPaw(pixels, width, height, rightShoulder, rightElbow, rightHand);
                DrawMicrophoneAt(pixels, width, height, rightHand, new Vector2(0.45f, 0.90f).normalized, 1.45f);
            }

            tex.SetPixels(pixels);
            tex.Apply();
            // PPU = 136 matches the compact world size of all other playable heroes while preserving tall athletic BMI proportions
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.10f), 136f);
        }

        private static void DrawSailorLimb(Color[] pixels, int width, int height,
            Vector2 upper, Vector2 mid, Vector2 lower, float upperRadius, float lowerRadius, Color mainCol, Color shadeCol)
        {
            DrawThickLine(pixels, width, height, upper, mid, (upperRadius + 2.0f) * 2f, OutlineDark);
            DrawThickLine(pixels, width, height, mid, lower, (lowerRadius + 2.0f) * 2f, OutlineDark);

            DrawThickLine(pixels, width, height, upper, mid, upperRadius * 2f, mainCol);
            DrawThickLine(pixels, width, height, mid, lower, lowerRadius * 2f, mainCol);

            // Subtle inner shadow along one side of the limb for 3D muscular volume
            DrawThickLine(pixels, width, height, upper + new Vector2(-2f, 0f), mid + new Vector2(-2f, 0f), upperRadius * 0.75f, shadeCol);
        }

        private static void DrawSailorArmWithPaw(Color[] pixels, int width, int height,
            Vector2 shoulder, Vector2 elbow, Vector2 hand)
        {
            DrawSailorLimb(pixels, width, height, shoulder, elbow, hand, 8.6f, 7.4f, SailorWhite, SailorMid);

            // Navy striped sailor cuff near wrist
            Vector2 forearmDir = (hand - elbow);
            Vector2 perp = forearmDir.sqrMagnitude > 0.001f
                ? new Vector2(-forearmDir.y, forearmDir.x).normalized
                : Vector2.right;
            Vector2 cuffPos = Vector2.Lerp(elbow, hand, 0.78f);
            DrawCuffStripes(pixels, width, height, cuffPos, perp, 7.0f);

            // Strong Pink Koala Hand/Paw with claws
            int hx = Mathf.RoundToInt(hand.x);
            int hy = Mathf.RoundToInt(hand.y);
            DrawCircle(pixels, width, height, hx, hy, 7, OutlineDark);
            DrawCircle(pixels, width, height, hx, hy, 5, FurPinkMid);
        }

        private static void DrawCuffStripes(Color[] pixels, int width, int height, Vector2 center, Vector2 tangent, float halfWidth)
        {
            Vector2 normal = new Vector2(-tangent.y, tangent.x);
            DrawThickLine(pixels, width, height, center - tangent * halfWidth, center + tangent * halfWidth, 2.0f, SailorNavy);
            Vector2 second = center + normal * 3.0f;
            DrawThickLine(pixels, width, height, second - tangent * halfWidth, second + tangent * halfWidth, 1.6f, SailorNavy);
        }

        private static void DrawFootPaw(Color[] pixels, int width, int height, Vector2 pos, Color furCol)
        {
            int fx = Mathf.RoundToInt(pos.x);
            int fy = Mathf.RoundToInt(pos.y);
            DrawEllipse(pixels, width, height, fx, fy, 11, 6, OutlineDark);
            DrawEllipse(pixels, width, height, fx, fy, 9, 4, furCol);
            // 3 neat dark koala claws
            DrawCircle(pixels, width, height, fx - 5, fy - 2, 1, OutlineDark);
            DrawCircle(pixels, width, height, fx, fy - 3, 1, OutlineDark);
            DrawCircle(pixels, width, height, fx + 5, fy - 2, 1, OutlineDark);
        }

        private static void DrawOutlinedEllipse(Color[] pixels, int width, int height,
            int cx, int cy, int rx, int ry, Color fillLight, Color fillMid, Color outline)
        {
            DrawEllipse(pixels, width, height, cx, cy, rx + 2, ry + 2, outline);
            DrawEllipse(pixels, width, height, cx, cy, rx, ry, fillMid);
            DrawEllipse(pixels, width, height, cx + 1, cy + 1, Mathf.Max(1, rx - 2), Mathf.Max(1, ry - 2), fillLight);
        }

        private static void DrawQuad(Color[] pixels, int width, int height, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            DrawTriangle(pixels, width, height, a, b, c, col);
            DrawTriangle(pixels, width, height, a, c, d, col);
        }

        private static void DrawMicrophoneAt(Color[] pixels, int width, int height, Vector2 handPos, Vector2 dir, float scale)
        {
            Vector2 handleEnd = handPos - dir * (7f * scale);
            Vector2 headCenter = handPos + dir * (12f * scale);
            DrawThickLine(pixels, width, height, handleEnd, headCenter, 3.2f * scale, OutlineDark);
            DrawThickLine(pixels, width, height, handleEnd, headCenter, 2.2f * scale, MicHandleDark);

            int hx = Mathf.RoundToInt(headCenter.x);
            int hy = Mathf.RoundToInt(headCenter.y);
            int rad = Mathf.Max(4, Mathf.RoundToInt(6.0f * scale));
            DrawCircle(pixels, width, height, hx, hy, rad + 1, OutlineDark);
            DrawCircle(pixels, width, height, hx, hy, rad, MicSilver);
            DrawCircle(pixels, width, height, hx - 1, hy + 2, Mathf.Max(1, rad / 2), Color.white);
        }

        private static Sprite BuildMicrophoneSprite()
        {
            const int w = 64;
            const int h = 64;
            Texture2D tex = CreateBlankTexture(w, h, "Koalaoke_Microphone");
            Color[] pixels = new Color[w * h];

            DrawThickLine(pixels, w, h, new Vector2(14, 32), new Vector2(40, 32), 5.5f, OutlineDark);
            DrawThickLine(pixels, w, h, new Vector2(16, 32), new Vector2(40, 32), 4.0f, MicHandleDark);
            DrawThickLine(pixels, w, h, new Vector2(36, 26), new Vector2(36, 38), 2.2f, SonicPink);

            DrawCircle(pixels, w, h, 46, 32, 11, OutlineDark);
            DrawCircle(pixels, w, h, 46, 32, 9, MicSilver);
            DrawCircle(pixels, w, h, 48, 35, 3, Color.white);

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite BuildSoundWaveSprite()
        {
            const int w = 64;
            const int h = 64;
            Texture2D tex = CreateBlankTexture(w, h, "Koalaoke_SoundWave");
            Color[] pixels = new Color[w * h];

            Vector2 center = new Vector2(20f, 32f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float dist = p.magnitude;
                    float angle = Mathf.Abs(Mathf.Atan2(p.y, p.x));
                    if (angle < 1.05f)
                    {
                        if (Mathf.Abs(dist - 16f) < 2.8f)
                        {
                            pixels[y * w + x] = SonicCyan;
                        }
                        else if (Mathf.Abs(dist - 26f) < 3.2f)
                        {
                            pixels[y * w + x] = SonicPink;
                        }
                        else if (Mathf.Abs(dist - 35f) < 2.5f)
                        {
                            pixels[y * w + x] = StarGold;
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite BuildMiniKoalaSprite()
        {
            const int w = 80;
            const int h = 80;
            Texture2D tex = CreateBlankTexture(w, h, "Koalaoke_MiniKoala");
            Color[] pixels = new Color[w * h];

            DrawEllipse(pixels, w, h, 40, 25, 14, 15, OutlineDark);
            DrawEllipse(pixels, w, h, 40, 25, 12, 13, SailorWhite);
            DrawTriangle(pixels, w, h, new Vector2(32, 36), new Vector2(48, 36), new Vector2(40, 24), SailorNavy);

            DrawCircle(pixels, w, h, 24, 52, 10, OutlineDark);
            DrawCircle(pixels, w, h, 24, 52, 8, FurPinkDeep);
            DrawCircle(pixels, w, h, 25, 51, 4, EarInnerGold);

            DrawCircle(pixels, w, h, 56, 52, 10, OutlineDark);
            DrawCircle(pixels, w, h, 56, 52, 8, FurPinkDeep);
            DrawCircle(pixels, w, h, 55, 51, 4, EarInnerGold);

            DrawEllipse(pixels, w, h, 40, 46, 15, 13, OutlineDark);
            DrawEllipse(pixels, w, h, 40, 46, 13, 11, FurPinkLight);
            DrawEllipse(pixels, w, h, 40, 41, 6, 4, SnoutWhite);
            DrawEllipse(pixels, w, h, 40, 45, 3, 4, NoseBlack);
            DrawCircle(pixels, w, h, 34, 48, 2, OutlineDark);
            DrawCircle(pixels, w, h, 46, 48, 2, OutlineDark);

            DrawEllipse(pixels, w, h, 40, 59, 9, 4, SailorWhite);
            DrawThickLine(pixels, w, h, new Vector2(32, 57), new Vector2(48, 57), 1.8f, SailorNavy);

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.25f), 64f);
        }

        private static Sprite BuildMusicAuraRingSprite()
        {
            const int size = 128;
            Texture2D tex = CreateBlankTexture(size, size, "Koalaoke_MusicAuraRing");
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = size * 0.46f;
            float innerR = size * 0.34f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x, y) - center;
                    float r = d.magnitude;
                    if (r <= outerR && r >= innerR)
                    {
                        float t = (r - innerR) / (outerR - innerR);
                        float alpha = Mathf.Sin(t * Mathf.PI);
                        float angle = Mathf.Atan2(d.y, d.x);
                        float wave = 0.5f + 0.5f * Mathf.Sin(angle * 8f);
                        Color c = Color.Lerp(SonicPink, SonicCyan, wave);
                        c.a = alpha * 0.85f;
                        pixels[y * size + x] = c;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite BuildSkillIcon(int slotIndex)
        {
            const int size = 96;
            Texture2D tex = CreateBlankTexture(size, size, "Koalaoke_SkillIcon_" + slotIndex);
            Color[] pixels = new Color[size * size];

            Color bgDark = slotIndex switch
            {
                0 => new Color(0.24f, 0.08f, 0.18f, 1f),
                1 => new Color(0.08f, 0.20f, 0.28f, 1f),
                2 => new Color(0.10f, 0.18f, 0.34f, 1f),
                _ => new Color(0.18f, 0.08f, 0.26f, 1f)
            };

            Color borderCol = slotIndex switch
            {
                0 => FurPinkDeep,
                1 => SonicCyan,
                2 => StarGold,
                _ => FurPinkLight
            };

            DrawBox(pixels, size, size, 0, 0, size, size, bgDark);
            DrawBox(pixels, size, size, 4, 4, size - 8, size - 8, borderCol);
            DrawBox(pixels, size, size, 8, 8, size - 16, size - 16, bgDark);

            if (slotIndex == 0)
            {
                // Q: 360-degree Microphone Omni-Slap
                DrawCircle(pixels, size, size, 48, 48, 30, new Color(1f, 0.4f, 0.75f, 0.35f));
                DrawMicrophoneAt(pixels, size, size, new Vector2(36, 36), new Vector2(0.7f, 0.7f).normalized, 2.2f);
            }
            else if (slotIndex == 1)
            {
                // E: Echoing Singing Sound Waves
                DrawCircle(pixels, size, size, 48, 48, 14, SonicPink);
                DrawCircle(pixels, size, size, 48, 48, 24, new Color(0.3f, 0.92f, 1f, 0.5f));
                DrawCircle(pixels, size, size, 48, 48, 34, new Color(1f, 0.88f, 0.3f, 0.35f));
                DrawMicrophoneAt(pixels, size, size, new Vector2(40, 38), Vector2.up, 1.8f);
            }
            else if (slotIndex == 2)
            {
                // R: Toc Bien Du Kich (Guerrilla Teleport Blitz across huge radius)
                DrawCircle(pixels, size, size, 48, 48, 32, new Color(0.28f, 0.93f, 1f, 0.28f));
                // Lightning zig-zag teleport trail
                DrawThickLine(pixels, size, size, new Vector2(18, 24), new Vector2(46, 52), 4.5f, SonicCyan);
                DrawThickLine(pixels, size, size, new Vector2(46, 52), new Vector2(36, 56), 4.5f, StarGold);
                DrawThickLine(pixels, size, size, new Vector2(36, 56), new Vector2(74, 76), 5.0f, StarGold);
                DrawMicrophoneAt(pixels, size, size, new Vector2(54, 34), new Vector2(0.6f, 0.8f).normalized, 1.9f);
            }
            else
            {
                // F: Protective Baby Koala Flock (2x Damage Knockback)
                DrawCircle(pixels, size, size, 48, 48, 32, new Color(0.3f, 0.95f, 1f, 0.35f));
                DrawCircle(pixels, size, size, 28, 36, 10, FurPinkLight);
                DrawCircle(pixels, size, size, 68, 36, 10, FurPinkLight);
                DrawCircle(pixels, size, size, 48, 62, 12, FurPinkDeep);
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 96f);
        }

        private static Texture2D CreateBlankTexture(int width, int height, string name)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            return tex;
        }

        private static void DrawBox(Color[] pixels, int width, int height, int x, int y, int w, int h, Color col)
        {
            int x0 = Mathf.Clamp(x, 0, width);
            int x1 = Mathf.Clamp(x + w, 0, width);
            int y0 = Mathf.Clamp(y, 0, height);
            int y1 = Mathf.Clamp(y + h, 0, height);
            for (int py = y0; py < y1; py++)
            {
                int row = py * width;
                for (int px = x0; px < x1; px++)
                {
                    pixels[row + px] = Blend(pixels[row + px], col);
                }
            }
        }

        private static void DrawCircle(Color[] pixels, int width, int height, int cx, int cy, int r, Color col)
        {
            DrawEllipse(pixels, width, height, cx, cy, r, r, col);
        }

        private static void DrawEllipse(Color[] pixels, int width, int height, int cx, int cy, int rx, int ry, Color col)
        {
            if (rx <= 0 || ry <= 0) return;
            int x0 = Mathf.Clamp(cx - rx, 0, width - 1);
            int x1 = Mathf.Clamp(cx + rx, 0, width - 1);
            int y0 = Mathf.Clamp(cy - ry, 0, height - 1);
            int y1 = Mathf.Clamp(cy + ry, 0, height - 1);
            float invRxSq = 1f / (rx * rx);
            float invRySq = 1f / (ry * ry);

            for (int py = y0; py <= y1; py++)
            {
                float dy = py - cy;
                int row = py * width;
                for (int px = x0; px <= x1; px++)
                {
                    float dx = px - cx;
                    if (dx * dx * invRxSq + dy * dy * invRySq <= 1f)
                    {
                        pixels[row + px] = Blend(pixels[row + px], col);
                    }
                }
            }
        }

        private static void DrawThickLine(Color[] pixels, int width, int height, Vector2 a, Vector2 b, float thickness, Color col)
        {
            float half = Mathf.Max(0.5f, thickness * 0.5f);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x) - half - 1f), 0, width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x) + half + 1f), 0, width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y) - half - 1f), 0, height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y) + half + 1f), 0, height - 1);

            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float halfSq = half * half;

            for (int py = y0; py <= y1; py++)
            {
                int row = py * width;
                for (int px = x0; px <= x1; px++)
                {
                    Vector2 p = new Vector2(px, py);
                    float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                    Vector2 closest = a + t * ab;
                    if ((p - closest).sqrMagnitude <= halfSq)
                    {
                        pixels[row + px] = Blend(pixels[row + px], col);
                    }
                }
            }
        }

        private static void DrawTriangle(Color[] pixels, int width, int height, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), 0, width - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), 0, width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), 0, height - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))), 0, height - 1);

            for (int py = y0; py <= y1; py++)
            {
                int row = py * width;
                for (int px = x0; px <= x1; px++)
                {
                    Vector2 p = new Vector2(px, py);
                    if (PointInTriangle(p, a, b, c))
                    {
                        pixels[row + px] = Blend(pixels[row + px], col);
                    }
                }
            }
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static Color Blend(Color dst, Color src)
        {
            if (src.a >= 0.999f) return src;
            if (src.a <= 0.001f) return dst;
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            Color rgb = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            rgb.a = outA;
            return rgb;
        }
    }
}
