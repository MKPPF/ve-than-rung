using TopDownGame.Online;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.EditorTools
{
    public static partial class TopDownGameBuilder
    {
        private static void CreateOnlineArenaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Arena Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4.8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.074f, 0.082f);
            cameraObject.AddComponent<AudioListener>();
            CreateLight();

            var ground = new GameObject("Arena Stone Floor").AddComponent<SpriteRenderer>();
            ground.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(EnvironmentArtRoot + "/CaveFloor.png");
            ground.drawMode = SpriteDrawMode.Tiled;
            ground.size = new Vector2(12.8f, 7.8f);
            ground.color = new Color(0.66f, 0.72f, 0.70f);
            ground.sortingOrder = -20;

            var arena = new GameObject("Online Duel").AddComponent<OnlineArenaController>();
            Set(arena, "arenaCamera", camera);
            Set(arena, "fighterIdle", PlayerIdleSprite());
            SetArray(arena, "fighterWalk", LoadDuelFrames("Run"));
            SetArray(arena, "fighterAttack", LoadDuelFrames("Attack"));
            EditorSceneManager.SaveScene(scene, SceneRoot + "/" + OnlineSession.ArenaScene + ".unity");
        }

        private static Sprite[] LoadDuelFrames(string action)
        {
            var frames = new Sprite[6];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{CharacterArtRoot}/PlayerV2/{action}_{i:00}.png");
            return frames;
        }
    }
}
