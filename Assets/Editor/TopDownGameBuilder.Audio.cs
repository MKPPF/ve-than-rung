using System;
using System.Collections.Generic;
using TopDownGame.Audio;
using UnityEditor;
using UnityEngine;

namespace TopDownGame.EditorTools
{
    public static partial class TopDownGameBuilder
    {
        private const string OriginalAudioRoot = "Assets/Audio/Original/";
        internal const string AudioCueRoot = "Assets/Resources/Audio/Cues/";

        internal static readonly (string name, AudioBus bus, float volume, int maxVoices)[] AuthoredAudio =
        {
            ("Music_Menu", AudioBus.Music, 0.48f, 1),
            ("Music_Lobby", AudioBus.Music, 0.44f, 1),
            ("Music_Exploration", AudioBus.Music, 0.44f, 1),
            ("Music_Boss", AudioBus.Music, 0.54f, 1),
            ("Music_Cave", AudioBus.Music, 0.43f, 1),
            ("Music_Rift", AudioBus.Music, 0.45f, 1),
            ("Ambient_Forest", AudioBus.Ambient, 0.23f, 1),
            ("Ambient_Cave", AudioBus.Ambient, 0.27f, 1),
            ("Ambient_Rift", AudioBus.Ambient, 0.24f, 1),
            ("Footstep_Grass", AudioBus.Sfx, 0.17f, 1),
            ("Footstep_Dirt", AudioBus.Sfx, 0.18f, 1),
            ("Footstep_Stone", AudioBus.Sfx, 0.17f, 1),
            ("Footstep_Water", AudioBus.Sfx, 0.17f, 1),
            ("Player_SwordSwing", AudioBus.Sfx, 0.34f, 2),
            ("Player_Crossbow", AudioBus.Sfx, 0.42f, 3),
            ("Player_StoneStrike", AudioBus.Sfx, 0.42f, 2),
            ("Player_Hit", AudioBus.Sfx, 0.45f, 2),
            ("Player_LevelUp", AudioBus.Sfx, 0.51f, 1),
            ("Pickup_Gold", AudioBus.Sfx, 0.31f, 1),
            ("Pickup_Equipment", AudioBus.Sfx, 0.38f, 1),
            ("Player_MeleeImpact", AudioBus.Sfx, 0.41f, 1),
            ("Player_BoltImpact", AudioBus.Sfx, 0.38f, 2),
            ("Player_ShotRelease", AudioBus.Sfx, 0.34f, 2),
            ("Skill_FireballLaunch", AudioBus.Sfx, 0.40f, 2),
            ("Skill_FireballImpact", AudioBus.Sfx, 0.52f, 2),
            ("Skill_IceDash", AudioBus.Sfx, 0.41f, 1),
            ("Skill_IceImpact", AudioBus.Sfx, 0.40f, 1),
            ("Skill_LightningStrike", AudioBus.Sfx, 0.47f, 1),
            ("Skill_ChainLightning", AudioBus.Sfx, 0.43f, 1),
            ("Skill_Heal", AudioBus.Sfx, 0.40f, 1),
            ("Skill_Shield", AudioBus.Sfx, 0.37f, 1),
            ("Skill_MeteorFall", AudioBus.Sfx, 0.33f, 1),
            ("Skill_MeteorImpact", AudioBus.Sfx, 0.55f, 1),
            ("Skill_VoidPulse", AudioBus.Sfx, 0.44f, 1),
            ("Skill_HoofImpact", AudioBus.Sfx, 0.34f, 2),
            ("Skill_StoneRise", AudioBus.Sfx, 0.41f, 1),
            ("Skill_StoneImpact", AudioBus.Sfx, 0.51f, 1),
            ("Skill_BronzeImpact", AudioBus.Sfx, 0.51f, 1),
            ("Enemy_Attack", AudioBus.Sfx, 0.24f, 2),
            ("Enemy_ArrowRelease", AudioBus.Sfx, 0.25f, 2),
            ("Enemy_MagicRelease", AudioBus.Sfx, 0.25f, 1),
            ("Enemy_Death", AudioBus.Sfx, 0.19f, 1),
            ("Enemy_Elite", AudioBus.Sfx, 0.30f, 1),
            ("Enemy_Boss", AudioBus.Sfx, 0.46f, 1),
            ("UI_Click", AudioBus.Ui, 0.24f, 1),
            ("Chest_Open", AudioBus.Sfx, 0.41f, 1),
            ("Portal_Travel", AudioBus.Sfx, 0.43f, 1),
            ("Player_Dodge", AudioBus.Sfx, 0.31f, 1),
            ("Game_Over", AudioBus.Sfx, 0.50f, 1),
        };

        private static void CreateRegionalAudio()
        {
            foreach (var definition in AuthoredAudio)
            {
                bool isLoop = definition.bus is AudioBus.Music or AudioBus.Ambient;
                string extension = isLoop ? ".ogg" : ".wav";
                string clipPath = OriginalAudioRoot + definition.name + extension;
                var clips = new List<AudioClip> { ImportAuthoredAudio(clipPath, isLoop) };
                string variantPath = OriginalAudioRoot + definition.name + "_02" + extension;
                if (AssetImporter.GetAtPath(variantPath) != null)
                    clips.Add(ImportAuthoredAudio(variantPath, isLoop));

                string cuePath = AudioCueRoot + definition.name + ".asset";
                AudioCue cue = AssetDatabase.LoadAssetAtPath<AudioCue>(cuePath);
                if (cue == null)
                {
                    cue = ScriptableObject.CreateInstance<AudioCue>();
                    AssetDatabase.CreateAsset(cue, cuePath);
                }
                SetArray(cue, "clips", clips.ToArray());
                Set(cue, "bus", definition.bus);
                Set(cue, "volume", definition.volume);
                Set(cue, "maxConcurrent", definition.maxVoices);
                Set(cue, "pitchRange", isLoop ? Vector2.one : new Vector2(0.95f, 1.05f));
                bool spatial = definition.name.StartsWith("Enemy_", StringComparison.Ordinal) ||
                    definition.name.EndsWith("Impact", StringComparison.Ordinal) ||
                    definition.name == "Skill_LightningStrike";
                Set(cue, "spatial", spatial);
                Set(cue, "minimumDistance", 3f);
                Set(cue, "maximumDistance", 13f);
            }
        }

        private static AudioClip ImportAuthoredAudio(string path, bool isLoop)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                throw new InvalidOperationException("Missing original audio: " + path);

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            AudioClipLoadType load = isLoop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            AudioCompressionFormat compression = isLoop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            if (settings.loadType != load || settings.compressionFormat != compression ||
                settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate)
            {
                settings.loadType = load;
                settings.compressionFormat = compression;
                settings.quality = 0.72f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<AudioClip>(path)
                ?? throw new InvalidOperationException("Could not import original audio: " + path);
        }
    }
}
