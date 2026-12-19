using Microsoft.AspNetCore.Identity;
using ShoppingMaui.Api.Data;

namespace ShoppingMaui.Api.Services;

public static class PasswordService
{
    private static readonly PasswordHasher<UserEntity> Hasher = new();

    public static string Hash(UserEntity user, string plainPassword) =>
        Hasher.HashPassword(user, plainPassword);

    public static bool Verify(UserEntity user, string providedPassword, out bool needsRehash)
    {
        needsRehash = false;
        if (string.IsNullOrEmpty(user.Password) || string.IsNullOrEmpty(providedPassword))
            return false;

        if (user.Password.StartsWith("AQAAAA", StringComparison.Ordinal))
        {
            var result = Hasher.VerifyHashedPassword(user, user.Password, providedPassword);
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                needsRehash = true;
                return true;
            }

            return result == PasswordVerificationResult.Success;
        }

        // Legacy plaintext password compatibility: verify and trigger transparent upgrade.
        if (string.Equals(user.Password, providedPassword, StringComparison.Ordinal))
        {
            needsRehash = true;
            return true;
        }

        return false;
    }
}
