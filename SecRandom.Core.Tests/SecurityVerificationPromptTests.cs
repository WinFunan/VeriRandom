using SecRandom.Services.Security;

namespace SecRandom.Core.Tests;

/// <summary>
///     An unattended IPC/URL command can ask for verification while every window is hidden. The dialog needs a real
///     root window, so the prompt must answer "cancelled" instead of handing null to FATaskDialog (which crashed the
///     application before this guard).
/// </summary>
public sealed class SecurityVerificationPromptTests
{
    [Fact]
    public async Task WithoutARootWindow_ThePromptIsCancelledInsteadOfCrashing()
    {
        var prompt = new SecurityVerificationPrompt();
        var request = new SecurityVerificationRequest(
            [SecurityFactor.Password],
            RequireAllSelectedFactors: true,
            LockoutRemaining: null);

        var result = await prompt.RequestAsync(
            null!,
            request,
            (_, _) => Task.FromResult(SecurityVerificationResult.Allowed),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsAuthorized);
        Assert.Equal(SecurityVerificationFailure.Cancelled, result.Failure);
    }
}
