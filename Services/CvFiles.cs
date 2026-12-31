namespace Portfolio.Services;

public static class CvFiles
{
    public const string English = "TomaszKraftCV.pdf";
    public const string Polish = "TomaszKraftCV_PL.pdf";

    public static string PathFor(string webRootPath, bool english) =>
        Path.Combine(webRootPath, "files", english ? English : Polish);
}
