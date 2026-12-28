namespace WPF_Premium.Controls;

internal static class TranslationConstants
{
    public const int MaximumInputLength = 20000;
    public const int EnglishChunkLength = 1500;
    public const int ChineseChunkLength = 600;

    public const string TranslationModelRootRelative = "TranslationModels";
    public const string EnglishToVietnameseDirectory = "en-vi";
    public const string ChineseToEnglishDirectory = "zh-en";
    public const string VietnameseToEnglishDirectory = "vi-en";
    public const string ConfigFileName = "config.txt";

    public const string EmptyTranslationMessage = "Bergamot returned an empty translation.";
    public const string EmptyTextMessage = "Text to translate cannot be empty.";
}