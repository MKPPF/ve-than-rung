using TopDownGame.Maps;
using UnityEditor;
using UnityEngine;

namespace TopDownGame.EditorTools
{
    /// <summary>Small authored plaza routes preserve the existing station approaches and compass landmark.</summary>
    public static partial class TopDownGameBuilder
    {
        private static void CreateLobbyVisitors()
        {
            var root=new GameObject("LobbyVisitors_Generated");
            Vector2[][] routes={
                new[]{new Vector2(-1.6f,-1.8f),new Vector2(0.3f,-1.8f),new Vector2(0.3f,-0.7f),new Vector2(-1.6f,-0.7f)},
                new[]{new Vector2(1.1f,-0.45f),new Vector2(4.5f,-0.45f),new Vector2(4.5f,-1.3f),new Vector2(1.1f,-1.3f)},
                new[]{new Vector2(0.7f,1.1f),new Vector2(3.6f,1.1f),new Vector2(3.6f,0.4f),new Vector2(0.7f,0.4f)}
            };
            Color[] colors={new Color(0.42f,0.70f,0.37f),new Color(0.75f,0.35f,0.27f),new Color(0.65f,0.43f,0.77f)};
            for(int i=0;i<routes.Length;i++)
                CreateLobbyWalker(root.transform, "Lữ khách " + (i + 1), routes[i], colors[i],
                    i, 0.65f + i * 0.09f, i * 1.7f, 2.5f + i * 0.8f);
            var decor=new GameObject("PlazaSupplies_Generated");
            foreach(var point in new[]{new Vector2(2.6f,-2.25f),new Vector2(-3.1f,1.45f)})
            {
                var prop=CreateSpriteProp("TravelSupplies",decor.transform,GeneratedPropSprite("ForgeSupplyClusterV3"),point,1.05f,8,false);
                // Low footprints keep paths consistent with the visual props.
                var blocker=new GameObject("SupplyFootprint",typeof(BoxCollider2D));blocker.transform.SetParent(decor.transform,false);
                blocker.transform.position=point+Vector2.down*0.33f;blocker.GetComponent<BoxCollider2D>().size=new Vector2(0.62f,0.32f);
            }
        }

        private static LobbyVisitor CreateLobbyWalker(Transform parent, string name, Vector2[] route, Color cloth,
            int palette, float speed, float delay, float rest)
        {
            var walker = new GameObject(name);
            walker.transform.SetParent(parent, false);
            walker.transform.position = route[0];
            var body = walker.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var movement = walker.AddComponent<LobbyVisitor>();
            SetVector2Array(movement, "route", route);
            Set(movement, "speed", speed);
            Set(movement, "initialDelay", delay);
            Set(movement, "restDuration", rest);

            var visual = new GameObject("Appearance");
            visual.transform.SetParent(walker.transform, false);
            visual.transform.localScale = Vector3.one * 0.72f;
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = PlayerIdleSprite();
            renderer.sortingOrder = 9;
            string path = "Assets/Settings/LobbyVisitorCloth" + palette + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/LobbyVisitorCloth.shader");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;
            material.SetColor("_Cloth", cloth);
            EditorUtility.SetDirty(material);
            renderer.sharedMaterial = material;

            var animator = walker.AddComponent<LobbyVisitorAnimator>();
            Set(animator, "movement", movement);
            Set(animator, "visual", renderer);
            Set(animator, "idle", PlayerIdleSprite());
            SetArray(animator, "rightFrames", CardinalPlayerWalkSprites("Right"));
            SetArray(animator, "upFrames", CardinalPlayerWalkSprites("Up"));
            SetArray(animator, "downFrames", CardinalPlayerWalkSprites("Down"));
            Set(animator, "strideLength", 0.72f);
            return movement;
        }
    }
}
