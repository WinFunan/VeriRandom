using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace SecRandom.Services.Security;

public sealed class SecurityVerificationPrompt : ISecurityVerificationPrompt
{
    private bool _isShowing;

    public async Task<SecurityVerificationResult> RequestAsync(
        TopLevel xamlRoot,
        SecurityVerificationRequest request,
        Func<SecurityVerificationResponse, CancellationToken, Task<SecurityVerificationResult>> verify,
        CancellationToken cancellationToken = default)
    {
        // An unattended IPC/URL command can arrive while every window is hidden (tray, floating window disabled).
        // FATaskDialog needs a real XamlRoot; handing it null used to crash the app, so the operation is refused the
        // same way a cancelled dialog would be. Callers treat "not authorized" as a normal denial.
        if (xamlRoot is null)
            return new SecurityVerificationResult(false, SecurityVerificationFailure.Cancelled);

        if (_isShowing)
            return new SecurityVerificationResult(false, SecurityVerificationFailure.Cancelled);

        _isShowing = true;
        try
        {
            return await SecurityVerificationDialog.ShowAsync(xamlRoot, request, verify, cancellationToken)
                .WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return new SecurityVerificationResult(false, SecurityVerificationFailure.Cancelled);
        }
        finally
        {
            _isShowing = false;
        }
    }
}
