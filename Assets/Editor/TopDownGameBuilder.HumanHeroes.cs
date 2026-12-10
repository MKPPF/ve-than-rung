using System;
using UnityEditor;
using UnityEngine;

namespace TopDownGame.EditorTools
{
    public static partial class TopDownGameBuilder
    {
        private const string HumanHeroAtlasRoot = CharacterArtRoot + "/Resources/HumanHeroes";

        private static void ConfigureHumanHeroAtlases()
        {
            string[] atlases =
            {
                "AnDuongVuongChibiWalk", "SonTinhChibiWalk", "ThanhGiongChibiWalk",
                "AnDuongVuongChibiAction", "SonTinhChibiAction", "ThanhGiongChibiAction",
                "AnDuongVuongChibiVertical", "SonTinhChibiVertical", "ThanhGiongChibiVertical",
                "ThanhGiongChibiMounted"
            };
            foreach (string atlas in atlases)
                ConfigureHumanHeroAtlas(atlas, FilterMode.Point);

            ConfigureHumanHeroAtlas("HeroSkillIcons", FilterMode.Bilinear);
        }

        private static void ConfigureHumanHeroAtlas(string name, FilterMode filter)
        {
            string path = HumanHeroAtlasRoot + "/" + name + ".png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new InvalidOperationException("Missing human hero sprite atlas: " + path);

            if (importer.textureType == TextureImporterType.Default &&
                importer.npotScale == TextureImporterNPOTScale.None &&
                importer.filterMode == filter && importer.wrapMode == TextureWrapMode.Clamp &&
                !importer.mipmapEnabled && importer.alphaIsTransparency &&
                importer.alphaSource == TextureImporterAlphaSource.FromInput &&
                importer.maxTextureSize == 2048 && importer.sRGBTexture &&
                importer.textureCompression == TextureImporterCompression.Uncompressed)
                return;

            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = filter;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.sRGBTexture = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
