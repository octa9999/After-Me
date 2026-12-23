using HeyClicky.App.Billing;
using HeyClicky.App.Services.Updates;

namespace HeyClicky.App.Services;

public sealed class AppServices
{
	public INotchPresenter Presenter { get; set; }

	public ICompanionSession Companion { get; set; }

	public IAgentService Agents { get; set; }

	public IAuthService Auth { get; set; }

	public IPermissionService Permissions { get; set; }

	public IMicrophoneCapture Microphone { get; set; }

	public IAudioOutput Audio { get; set; }

	public IShortcutMonitor Shortcuts { get; set; }

	public IScreenCaptureService Capture { get; set; }

	public ICursorOverlay Cursor { get; set; }

	public IHighlightOverlay Highlight { get; set; }

	public IAppSettings Settings { get; set; }

	public IUpdateService Updates { get; set; } = NullUpdateService.Instance;

	public BillingUi? Billing { get; set; }
}
