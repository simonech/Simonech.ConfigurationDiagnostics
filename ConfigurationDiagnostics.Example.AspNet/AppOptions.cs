/// <summary>
/// Example options bound from the App configuration section.
/// </summary>
public class AppOptions
{
    /// <summary>
    /// Gets or sets the application name.
    /// </summary>
    public string Name { get; set; } = "DefaultApp";

    /// <summary>
    /// Gets or sets the environment label shown by the example app.
    /// </summary>
    public string EnvironmentLabel { get; set; } = "DefaultEnv";

    /// <summary>
    /// Gets or sets the UI theme name for demonstration.
    /// </summary>
    public string Theme { get; set; } = "DefaultTheme";

    public SecurityAppOptions Security { get; set; } = new SecurityAppOptions();

    public IList<string> SupportedCultures { get; set; } = new List<string> { "en-US", "fr-FR" };
}

public class SecurityAppOptions
{
    public bool EnableMFA { get; set; }

    public string MFAName { get; set; } = "DefaultMFA";
}
