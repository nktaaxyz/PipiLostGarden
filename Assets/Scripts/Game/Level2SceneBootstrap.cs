using UnityEngine;
using UnityEngine.SceneManagement;

internal static class Level2SceneBootstrap
{
    private const string LevelSceneName = "Level2CandyRiver";

    public static bool IsTargetScene(Scene scene)
    {
        return scene.IsValid() && scene.name == LevelSceneName;
    }
}
