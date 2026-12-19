using System.Runtime.InteropServices;

namespace HashPad.Models;

internal partial class MessageSound
{
	#region Win32

	[LibraryImport("User32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool MessageBeep(uint uType);

	private enum SoundName : uint
	{
		Beep = 0x00,
		Hand = 0x10,
		Question = 0x20,
		Exclamation = 0x30,
		Asterisk = 0x40
	}

	#endregion

	#region Instance

	private readonly SoundName _name;

	private MessageSound(SoundName name) => this._name = name;

	public void Play() => MessageBeep((uint)_name);

	#endregion

	public static MessageSound Asterisk => new(SoundName.Asterisk);
	public static MessageSound Beep => new(SoundName.Beep);
	public static MessageSound Exclamation => new(SoundName.Exclamation);
	public static MessageSound Hand => new(SoundName.Hand);
	public static MessageSound Question => new(SoundName.Question);
}