namespace TestTask.Services;

public class UrlShortenerService
{
    private const string alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    
    private readonly Random _rand = Random.Shared;

    public string GenerateCode(int length = 6)
    {
        var code = new char[length];

        for (int i = 0; i < length; i++)
        {
            code[i] = alphabet[_rand.Next(alphabet.Length)];
        }

        return new string(code);
    }
}