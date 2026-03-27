namespace WeakestLink.Core;

public static class Constants
{
    public const string DatabaseFile = "weakestlink.db";
    public const string AppSettingsFile = "app_settings.json";
    public const string QuestionsFile = "questions.json";
    public const string FinalQuestionsFile = "final_questions.json";
    public const string QuestionsFileEn = "questions_en.json";
    public const string FinalQuestionsFileEn = "final_questions_en.json";

    public static readonly int[] FallbackBankChain = [1000, 2000, 5000, 10000, 20000, 30000, 40000, 50000];
}
