public enum MenuStartMode { None, NewGame, LoadGame }

public static class MenuLaunch
{
    public const string MenuScene = "MainMenu";
    public const string GameScene = "1";
    private static MenuStartMode pending;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Clear() => pending = MenuStartMode.None;

    public static void Queue(MenuStartMode mode) => pending = mode;

    // Команда расходуется один раз: повторный вход в сцену не загружает старую игру неожиданно.
    public static MenuStartMode Consume()
    {
        var mode = pending;
        pending = MenuStartMode.None;
        return mode;
    }
}
