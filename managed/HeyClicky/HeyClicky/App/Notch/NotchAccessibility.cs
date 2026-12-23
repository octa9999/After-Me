using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace HeyClicky.App.Notch;

public static class NotchAccessibility
{
	private static string? last;

	public static string Describe(NotchPresentation presentation)
	{
		if (!(presentation is NotchPresentation.Idle))
		{
			if (!(presentation is NotchPresentation.TextInput))
			{
				if (presentation is NotchPresentation.TextResponse textResponse)
				{
					if (textResponse.IsThinking)
					{
						return "HeyClicky is thinking";
					}
					return string.IsNullOrWhiteSpace(textResponse.Answer) ? "HeyClicky answer" : ("HeyClicky: " + Trim(textResponse.Answer));
				}
				if (!(presentation is NotchPresentation.OnboardingPinned))
				{
					if (presentation is NotchPresentation.LiveEvent liveEvent)
					{
						NotchLiveEvent notchLiveEvent = liveEvent.Event;
						return (notchLiveEvent is NotchLiveEvent.ActivityListening) ? "Listening" : ((notchLiveEvent is NotchLiveEvent.ActivityThinking) ? "Thinking" : ((notchLiveEvent is NotchLiveEvent.ActivitySpeaking) ? "Speaking" : ((notchLiveEvent is NotchLiveEvent.ActivityCustomStatus activityCustomStatus) ? activityCustomStatus.Label : ((notchLiveEvent is NotchLiveEvent.Dictation dictation) ? dictation.Label : ((notchLiveEvent is NotchLiveEvent.AgentTask agentTask) ? (agentTask.Title + ": " + agentTask.Status) : ((notchLiveEvent is NotchLiveEvent.AgentMultiActivity agentMultiActivity) ? $"{agentMultiActivity.Count} Clickys working" : ((notchLiveEvent is NotchLiveEvent.MicrophoneTrouble microphoneTrouble) ? microphoneTrouble.Message : ((notchLiveEvent is NotchLiveEvent.VoiceReplyMutedCopiedToClipboard) ? "Your sound is off. The reply was copied to your clipboard" : ((notchLiveEvent is NotchLiveEvent.DictationCopiedToClipboard) ? "Copied to your clipboard. Press Ctrl+V to paste" : ((notchLiveEvent is NotchLiveEvent.AppUpdated appUpdated) ? ("HeyClicky updated. You're on version " + appUpdated.Version) : ((notchLiveEvent is NotchLiveEvent.DictionaryWordLearned dictionaryWordLearned) ? ("Added " + dictionaryWordLearned.Word + " to your dictionary") : ((notchLiveEvent is NotchLiveEvent.RestingMark) ? "HeyClicky, working" : ((notchLiveEvent is NotchLiveEvent.ClickyUpdate clickyUpdate) ? ((clickyUpdate.Kind == "done") ? "A job is done" : ((clickyUpdate.Kind == "failed") ? "A job didn't finish" : "A job needs you")) : ((!(notchLiveEvent is NotchLiveEvent.AgentPeek)) ? "HeyClicky" : "HeyClicky"))))))))))))));
					}
					return "HeyClicky";
				}
				return "HeyClicky setup";
			}
			return "Type to HeyClicky";
		}
		return "HeyClicky";
	}

	private static string Trim(string text)
	{
		if (text.Length > 200)
		{
			return text.Substring(0, 200);
		}
		return text;
	}

	public static void Announce(FrameworkElement root, NotchPresentation presentation)
	{
		string text = Describe(presentation);
		if (text == last)
		{
			return;
		}
		last = text;
		AutomationProperties.SetName(root, text);
		AutomationProperties.SetLiveSetting(root, AutomationLiveSetting.Polite);
		try
		{
			if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
			{
				(FrameworkElementAutomationPeer.FromElement(root) ?? FrameworkElementAutomationPeer.CreatePeerForElement(root))?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
			}
		}
		catch
		{
		}
	}
}
