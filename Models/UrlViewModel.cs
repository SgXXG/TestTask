namespace TestTask.Models;

public class UrlViewModel
{
    public int ID { get; set; }
    public string longUrl { get; set; } = string.Empty;
    public string shortCode { get; set; } = string.Empty;
    public DateTime createDate { get; set; } = DateTime.Now;
    public int clickCount { get; set; }
}