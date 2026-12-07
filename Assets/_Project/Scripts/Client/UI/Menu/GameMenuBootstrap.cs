using UnityEngine;

public static class GameMenuBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateGameMenu()
    {
        GameObject menu = Object.Instantiate(Resources.Load<GameObject>("GameMenu"));
        menu.name = "GameMenu";
        Object.DontDestroyOnLoad(menu);
    }
}
