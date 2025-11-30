namespace AuthSystem.Services;

public interface IPasswordHasher
{
    (string hash, string salt) CreateHash(string password);
    bool Verify(string password, string hash, string salt);
}
