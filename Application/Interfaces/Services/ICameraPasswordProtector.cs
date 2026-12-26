namespace Application.Interfaces.Services
{
    public interface ICameraPasswordProtector
    {
        string Protect(string plainText);
        string Unprotect(string protectedText);
    }
}
