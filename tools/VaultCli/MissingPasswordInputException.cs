namespace VaultCli;

/// <summary>
/// Raised when <c>--password-stdin</c> is used but standard input has no line left
/// for a password prompt (for example, create given one line instead of two).
/// </summary>
internal sealed class MissingPasswordInputException(string message) : Exception(message);
