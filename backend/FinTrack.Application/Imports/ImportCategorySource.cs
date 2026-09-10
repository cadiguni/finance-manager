namespace FinTrack.Application.Imports;

/// <summary>Where the category of an imported row came from, so the preview can explain itself.</summary>
public enum ImportCategorySource
{
    None = 0,

    /// <summary>The file carried a categoryId.</summary>
    File = 1,

    /// <summary>A keyword rule the user registered matched the description.</summary>
    Rule = 2,

    /// <summary>Guessed from the merchant name by <see cref="CategorySuggestions"/>.</summary>
    Suggestion = 3,

    /// <summary>Nothing matched, so the default category chosen for this import was used.</summary>
    Default = 4,

    /// <summary>Nothing matched and no default was chosen, so it landed in "Outros".</summary>
    Fallback = 5
}
