using UnityEngine;

// Square arena. Invisible walls block ONLY the player; enemies and bullets pass through,
// so enemies can spawn outside the arena and drive in.
public class ArenaBounds : MonoBehaviour
{
    public const int WallLayer = 8;
    public const int PlayerLayer = 9;
    public const int EnemyLayer = 10;
    public const int WallMask = 1 << WallLayer;

    public float halfSize = 505f;
    public float wallHeight = 20f;

    public static float Half = 505f;

    void Awake()
    {
        Half = halfSize;
        for (int l = 0; l < 32; l++) Physics.IgnoreLayerCollision(WallLayer, l, true);
        Physics.IgnoreLayerCollision(WallLayer, PlayerLayer, false);

        float t = 2f;   // wall thickness
        MakeWall(new Vector3(0, wallHeight / 2, halfSize + t / 2), new Vector3(halfSize * 2 + t * 2, wallHeight, t));
        MakeWall(new Vector3(0, wallHeight / 2, -halfSize - t / 2), new Vector3(halfSize * 2 + t * 2, wallHeight, t));
        MakeWall(new Vector3(halfSize + t / 2, wallHeight / 2, 0), new Vector3(t, wallHeight, halfSize * 2));
        MakeWall(new Vector3(-halfSize - t / 2, wallHeight / 2, 0), new Vector3(t, wallHeight, halfSize * 2));
    }

    void MakeWall(Vector3 pos, Vector3 size)
    {
        var go = new GameObject("ArenaWall") { layer = WallLayer };
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
    }

    public static bool Inside(Vector3 p) => Mathf.Abs(p.x) < Half && Mathf.Abs(p.z) < Half;
}
