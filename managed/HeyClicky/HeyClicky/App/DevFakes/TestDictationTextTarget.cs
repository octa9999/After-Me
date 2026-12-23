using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.App.DevFakes;

public sealed class TestDictationTextTarget : IDictationTextTarget
{
	public Task<DictationFocus?> CaptureFocusAsync(CancellationToken ct = default) => Task.FromResult<DictationFocus?>(null);

	public DictationWorkApp? ForegroundWorkApp() => null;

	public Task<DictationInsertOutcome> InsertAsync(string text, DictationFocus focus, System.Action<string, int>? onPasteVerification = null) => Task.FromResult(DictationInsertOutcome.FocusLost);

	public Task<bool> BlindPasteAsync(string text, DictationWorkApp app) => Task.FromResult(false);

	public Task<bool> CopyToClipboardAsync(string text) => Task.FromResult(true);

	public Task<string?> ReadFieldValueAsync(DictationFocus focus) => Task.FromResult<string?>(null);
}
