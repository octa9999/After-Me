namespace HeyClicky;

public static class OpenClickyHotkeys
{
	private static readonly HotkeyModifiers LegacyPushToTalkModifiers = HotkeyModifiers.Control | HotkeyModifiers.Alt;

	public static bool IsVoiceInputAction(ShortcutAction action)
	{
		return action is ShortcutAction.PushToTalkDown
			or ShortcutAction.PushToTalkUp
			or ShortcutAction.DictationDown
			or ShortcutAction.DictationUp
			or ShortcutAction.DictationCancel
			or ShortcutAction.HandsFreeDictationToggle;
	}

	public static HotkeyBindings Migrate(HotkeyBindings? saved)
	{
		if (saved == null)
		{
			return HotkeyBindings.Defaults;
		}

		bool hasRecoveredDefaults = saved.PushToTalk.Modifiers == LegacyPushToTalkModifiers
			&& saved.PushToTalk.Trigger == HotkeyTrigger.Hold
			&& saved.TextMode.Modifiers == HotkeyModifiers.Control
			&& saved.TextMode.Trigger == HotkeyTrigger.DoubleTap;

		return hasRecoveredDefaults
			? HotkeyBindings.Defaults with { Dictation = saved.Dictation, HandsFreeDictation = saved.HandsFreeDictation }
			: saved;
	}
}
