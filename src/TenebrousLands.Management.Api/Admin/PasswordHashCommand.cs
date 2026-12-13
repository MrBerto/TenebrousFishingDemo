namespace TenebrousLands.Management.Api.Admin;

/// <summary>
/// <c>dotnet run --project src/TenebrousLands.Management.Api -- hash-password</c> reads a password from standard input
/// and prints the hash to put in <c>Admin__PasswordHash</c>, so the password itself is never stored anywhere.
/// </summary>
public static class PasswordHashCommand
{
    public static bool TryRun(string[] args)
    {
        if (args.Length != 1 || args[0] != "hash-password")
            return false;

        Console.Error.Write("Admin password: ");
        var password = Console.ReadLine();
        if (string.IsNullOrEmpty(password))
            throw new InvalidOperationException("No password was given.");

        Console.WriteLine(AdminSignIn.HashPassword(password));
        return true;
    }
}
