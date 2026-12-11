namespace StudentCommissionsHub.Models;

// The reasons a student can choose when reporting a listing or a user.
public static class ReportReasons
{
    public const string AcademicDishonesty = "Academic dishonesty (doing graded work for someone else)";
    public const string Scam = "Scam or fraud";
    public const string Inappropriate = "Inappropriate or offensive content";
    public const string Harassment = "Harassment";
    public const string Spam = "Spam or fake listing";
    public const string Other = "Other";

    public static readonly string[] All = { AcademicDishonesty, Scam, Inappropriate, Harassment, Spam, Other };
}
