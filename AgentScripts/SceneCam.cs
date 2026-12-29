using UnityEditor;
using UnityEngine;

public static class SceneCam
{
    // args: pivot x, z, size, pitch, yaw
    public static int Set(float x, float z, float size, float pitch, float yaw)
    {
        var sv = SceneView.lastActiveSceneView ?? SceneView.sceneViews[0] as SceneView;
        sv.orthographic = false;
        sv.LookAtDirect(new Vector3(x, 0, z), Quaternion.Euler(pitch, yaw, 0), size);
        sv.Repaint();
        return 1;
    }
}
