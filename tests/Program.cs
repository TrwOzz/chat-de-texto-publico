using System;
using System.IO;
using System.IO.Compression;
using ChatDeTexto;
using ExitGames.Client.Photon;
using Photon.Realtime;
using PhotonRoom = Photon.Realtime.Room;
using UnityEngine;
using UnityEngine.InputSystem;

internal static class Program
{
    private sealed class Participant(string name, int actor) : Photon.Realtime.Player(name, actor, false);

    private static void Main(string[] args)
    {
        if (args is ["--package", var path])
        {
            TestPackage(path);
            return;
        }

        Action[] tests =
        {
            PluginDiscovery, OpenWithT, JumpAndChat, EnterFromKeyboard, VoiceShortcuts, MenuShortcuts, VoiceFromKeyboard,
            RoundTrip, CancelOrBlank, RetryAfterFailure, InvalidPackets,
            SenderRestrictions, MessageLimits, SenderCooldown, BoundedHistory, PortugueseSpeech,
            VoiceDelivery, VoicePermissions, InvalidAudio, MenuControls, SavedVoice, LongSpeech
        };
        foreach (var test in tests)
        {
            test();
            Console.WriteLine($"OK  {test.Method.Name}");
        }
        if (args.Length == 1)
            TestPiperModels(args[0]);
    }

    private static void TestPackage(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        foreach (string file in new[] { "ChatDeTexto.dll", "ChatDeTexto.Voz.exe", "README.md", "Vozes/LEIA-ME.txt" })
        {
            string entry = "Plugins/ChatDeTexto/" + file;
            if (archive.GetEntry(entry) is not { Length: > 0 })
                throw new System.IO.InvalidDataException($"Arquivo ausente ou vazio no ZIP: {entry}");
        }
        Console.WriteLine("OK  TestPackage");
    }

    private static void TestPiperModels(string folder)
    {
        var voices = new System.Collections.Generic.List<SpeechVoice>();
        SpeechEngine.AddModels(voices, Path.GetFullPath(folder));
        Equal(true, voices.Count > 0);
        foreach (var voice in voices)
        {
            var samples = SpeechEngine.Render(voice, "Atenção, estou aqui.", 1, -1);
            CheckAudio(samples);
            var encoded = Audio(1, samples);
            CheckAudio(VoicePacket.Decode(encoded));
            Console.WriteLine($"OK  {voice.Name}  {samples.Length} amostras  {encoded.Length} bytes");
        }
    }

    private static void Equal<T>(T expected, T actual)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"Esperado [{expected}], recebido [{actual}].");
    }

    private static ChatSession NewSession()
    {
        var room = new PhotonRoom("teste", new RoomOptions(), true);
        room.AddPlayer(new Participant("Ana", 1));
        room.AddPlayer(new Participant("João", 2));
        return new ChatSession(room, new VoiceSettings());
    }

    private static string Text(string message) => new ChatPacket(message, 0).Encode();

    private static byte[] Audio(int id, float[] samples) => VoicePacket.EncodeAsync(id, samples).GetAwaiter().GetResult();

    private static EventData Packet(int actor, object payload)
    {
        var packet = new EventData { Code = ChatPacket.Code };
        packet.Parameters[packet.SenderKey] = actor;
        packet.Parameters[packet.CustomDataKey] = payload;
        return packet;
    }

    private static void PluginDiscovery()
    {
        var assembly = typeof(ChatSession).Assembly;
        string folder = Directory.CreateTempSubdirectory().FullName;
        string path = Path.Combine(folder, Path.GetFileName(assembly.Location));
        File.Copy(assembly.Location, path);
        try
        {
            Equal(true, Plugin.FindDllInDirectory(folder, out string found, out string guid));
            Equal(path, found);
            Equal("br.chatdetexto", guid);
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(folder);
        }
    }

    private static void RoundTrip()
    {
        var ana = NewSession();
        var joao = NewSession();
        ana.Open();
        ana.Draft = "  Atenção, a câmera!  ";
        ana.Submit(1, 0, payload =>
        {
            var protocol = new Protocol18();
            var bytes = protocol.Serialize(Packet(1, payload));
            joao.Receive((EventData)protocol.Deserialize(bytes), 0, _ => true);
            return true;
        });
        Equal(false, ana.IsOpen);
        Equal("", ana.Draft);
        Equal("Você: Atenção, a câmera!", ana.History.Lines[0].Text);
        Equal("Ana #1: Atenção, a câmera!", joao.History.Lines[0].Text);
    }

    private static void OpenWithT()
    {
        foreach (var (legacy, modern) in new[] { (KeyCode.T, Key.None), (KeyCode.None, Key.T), (KeyCode.T, Key.T) })
        {
            var chat = NewSession();
            var menu = new VoiceMenu(chat.Settings);
            var keyboard = new ChatKeyboard(code => code == legacy, key => key == modern, () => true);
            Equal(true, keyboard.CapturesGameInput(chat));
            keyboard.Read(chat, menu, UnexpectedSend, UnexpectedPreview);
            Equal(true, chat.IsOpen);
            Equal("", chat.Draft);
            Equal(true, keyboard.IsOpeningKey(KeyCode.T, '\0'));
            Equal(true, keyboard.IsOpeningKey(KeyCode.None, 't'));
            Equal(true, keyboard.IsOpeningKey(KeyCode.None, 'T'));
            Equal(false, keyboard.IsOpeningKey(KeyCode.None, 'a'));
            chat.Draft = "Teste";
            keyboard.Read(chat, menu, UnexpectedSend, UnexpectedPreview);
            Equal(false, keyboard.IsOpeningKey(KeyCode.T, 't'));
            Equal(true, chat.IsOpen);
            Equal("Teste", chat.Draft);
        }
    }

    private static void JumpAndChat()
    {
        var chat = NewSession();
        var menu = new VoiceMenu(chat.Settings);
        var pressed = Key.Space;
        bool holdingT = false;
        var keyboard = new ChatKeyboard(_ => false, key => key == pressed, () => holdingT);
        void Read() => keyboard.Read(chat, menu, UnexpectedSend, UnexpectedPreview);

        Equal(false, keyboard.CapturesGameInput(chat));
        Read();
        Equal(false, chat.IsOpen);
        pressed = Key.T;
        holdingT = true;
        Equal(true, keyboard.CapturesGameInput(chat));
        Read();
        pressed = Key.None;
        Read();
        Equal(true, keyboard.IsOpeningKey(KeyCode.None, 't'));
        holdingT = false;
        Read();
        Equal(false, keyboard.IsOpeningKey(KeyCode.None, 't'));
        pressed = Key.Space;
        Equal(true, keyboard.CapturesGameInput(chat));
        pressed = Key.Escape;
        Read();
        pressed = Key.Space;
        Equal(false, keyboard.CapturesGameInput(chat));
    }

    private static void EnterFromKeyboard()
    {
        foreach (var (legacy, modern) in new[] { (KeyCode.Return, Key.None), (KeyCode.KeypadEnter, Key.None),
            (KeyCode.None, Key.Enter), (KeyCode.None, Key.NumpadEnter) })
        {
            var room = new PhotonRoom("solo", new RoomOptions(), true);
            room.AddPlayer(new Participant("Ana", 1));
            var chat = new ChatSession(room, new VoiceSettings());
            int sends = 0;
            void Submit(ChatSession draft) => draft.Submit(1, 0, payload =>
            {
                Equal("olá", ChatPacket.Decode(Packet(1, payload))?.Text);
                sends++;
                return true;
            });

            var menu = new VoiceMenu(chat.Settings);
            var keyboard = new ChatKeyboard(code => code == legacy, key => key == modern, () => false);
            var idle = new ChatKeyboard(_ => false, _ => false, () => false);
            Equal(false, keyboard.CapturesGameInput(chat));
            keyboard.Read(chat, menu, Submit, UnexpectedPreview);
            Equal(false, chat.IsOpen);
            var open = new ChatKeyboard(code => code == KeyCode.T, _ => false, () => true);
            open.Read(chat, menu, Submit, UnexpectedPreview);
            Equal(true, chat.IsOpen);
            chat.Draft = "olá";
            idle.Read(chat, menu, Submit, UnexpectedPreview);
            Equal("olá", chat.Draft);
            keyboard.Read(chat, menu, Submit, UnexpectedPreview);
            idle.Read(chat, menu, Submit, UnexpectedPreview);
            Equal(false, chat.IsOpen);
            Equal("", chat.Draft);
            Equal(1, sends);
            Equal("Você: olá", chat.History.Lines[0].Text);
        }
    }

    private static void UnexpectedPreview() => throw new InvalidOperationException("Prévia inesperada.");

    private static void UnexpectedSend(ChatSession chat) => throw new InvalidOperationException("Envio inesperado.");

    private static void VoiceShortcuts()
    {
        var chat = NewSession();
        var menu = new VoiceMenu(chat.Settings);
        var notices = new System.Collections.Generic.List<string>();
        menu.Changed += notices.Add;
        void Press(Key key, KeyCode legacy = KeyCode.None) => new ChatKeyboard(k => k == legacy, k => k == key, () => false)
            .Read(chat, menu, UnexpectedSend, UnexpectedPreview);

        Press(Key.F7);
        Equal(true, chat.Settings.Speak);
        Equal(true, chat.Settings.Listen);
        Equal(true, notices[0].Contains("F7"));
        Press(Key.F8);
        Equal(false, chat.Settings.Listen);
        Equal(true, notices[1].Contains("F8"));
        Equal(true, chat.Settings.HearSelf);
        Equal(false, chat.IsOpen);
        chat.Open();
        chat.Draft = "ainda escrevendo";
        Press(Key.F7, KeyCode.F7);
        Press(Key.None, KeyCode.F8);
        Equal(false, chat.Settings.Speak);
        Equal(true, chat.Settings.Listen);
        Equal(4, notices.Count);
        Equal("ainda escrevendo", chat.Draft);
    }

    private static void MenuShortcuts()
    {
        var chat = NewSession();
        var menu = new VoiceMenu(chat.Settings);
        int previews = 0;
        void Press(Key key) => new ChatKeyboard(_ => false, k => k == key, () => false)
            .Read(chat, menu, UnexpectedSend, () => previews++);

        Press(Key.Tab);
        Equal(false, chat.InMenu);
        Press(Key.F9);
        Equal(true, chat.InMenu);
        Press(Key.DownArrow);
        Press(Key.RightArrow);
        Equal(1, chat.Settings.Speed);
        Press(Key.LeftArrow);
        Equal(0, chat.Settings.Speed);
        Press(Key.UpArrow);
        Equal(0, menu.Selection);
        Press(Key.F9);
        Equal(false, chat.InMenu);
        Equal(false, chat.IsOpen);
        Press(Key.T);
        chat.Draft = "rascunho";
        Press(Key.Tab);
        Equal(true, chat.InMenu);
        Press(Key.Enter);
        Equal(1, previews);
        Press(Key.Escape);
        Equal(false, chat.InMenu);
        Equal(true, chat.IsOpen);
        Equal("rascunho", chat.Draft);
    }

    private static void VoiceFromKeyboard()
    {
        var chat = NewSession();
        var menu = new VoiceMenu(chat.Settings);
        string spoken = "";
        chat.SpeechRequested += (_, text) => spoken = text;
        void Press(KeyCode key) => new ChatKeyboard(k => k == key, _ => false, () => false)
            .Read(chat, menu, draft => draft.Submit(1, 0, _ => true), UnexpectedPreview);

        Press(KeyCode.T);
        chat.Draft = "Olá!";
        Press(KeyCode.F9);
        Press(KeyCode.F7);
        Press(KeyCode.F8);
        Equal(false, chat.Settings.Listen);
        Press(KeyCode.Escape);
        Equal("", spoken);
        Press(KeyCode.Return);
        Equal("Olá!", spoken);
        Equal(1, chat.History.Lines.Count);
    }

    private static void CancelOrBlank()
    {
        var chat = NewSession();
        chat.Open();
        chat.Draft = "segredo";
        chat.Close();
        chat.Open();
        Equal("", chat.Draft);
        chat.Draft = "  \t\n\u200B ";
        chat.Submit(1, 0, _ => throw new InvalidOperationException());
        Equal(false, chat.IsOpen);
        Equal(0, chat.History.Lines.Count);
    }

    private static void RetryAfterFailure()
    {
        var chat = NewSession();
        chat.Open();
        chat.Draft = "volta";
        chat.Submit(1, 0, _ => false);
        Equal(true, chat.IsOpen);
        Equal("volta", chat.Draft);
        Equal(true, chat.Notice.Length > 0);
        Equal(0, chat.History.Lines.Count);
        chat.Submit(1, 0, _ => true);
        Equal(1, chat.History.Lines.Count);
        Equal("", chat.Notice);
    }

    private static void InvalidPackets()
    {
        var otherCode = Packet(1, Text("oi"));
        otherCode.Code++;
        Equal(null, ChatPacket.Decode(otherCode));
        Equal(null, ChatPacket.Decode(Packet(1, 42)));
        Equal(null, ChatPacket.Decode(Packet(1, "outro mod")));
        Equal(null, ChatPacket.Decode(Packet(0, Text("oi"))));
        Equal(null, ChatPacket.Decode(Packet(1, Text("\n \r"))));
        Equal(null, ChatPacket.Decode(Packet(1, Text(new string('a', ChatPacket.Limit + 1)))));
        Equal(null, ChatPacket.Decode(Packet(1, new ChatPacket("oi", -1).Encode())));
    }

    private static void SenderRestrictions()
    {
        var chat = NewSession();
        var payload = Text("oi");
        chat.Receive(Packet(3, payload), 0, _ => true);
        chat.Receive(Packet(1, payload), 0, _ => false);
        Equal(0, chat.History.Lines.Count);
        chat.Receive(Packet(1, payload), 0, _ => true);
        Equal(1, chat.History.Lines.Count);
    }

    private static void MessageLimits()
    {
        var full = new string('ã', ChatPacket.Limit);
        Equal(full, ChatPacket.Decode(Packet(1, Text(full)))?.Text);
        Equal(full[..^1], ChatPacket.Clean(full[..^1] + "🎥"));
        Equal("é 🎥", ChatPacket.Clean("é\n\u202E🎥\uD800"));
        Equal("Jogador #2", ChatPacket.SenderName(null, 2));
        Equal("Ana #2", ChatPacket.SenderName("\nAna\u200B", 2));
    }

    private static void SenderCooldown()
    {
        var chat = NewSession();
        var payload = Text("aqui");
        chat.Receive(Packet(1, payload), 0, _ => true);
        chat.Receive(Packet(1, payload), 0.49, _ => true);
        chat.Receive(Packet(2, payload), 0.49, _ => true);
        Equal(2, chat.History.Lines.Count);
        chat.Receive(Packet(1, payload), 0.5, _ => true);
        Equal(3, chat.History.Lines.Count);
    }

    private static void BoundedHistory()
    {
        var chat = NewSession();
        for (int i = 0; i < 12; i++)
            chat.Receive(Packet(2, Text(i.ToString())), i, _ => true);
        Equal(8, chat.History.Lines.Count);
        Equal("João #2: 4", chat.History.Lines[0].Text);
        Equal("João #2: 11", chat.History.Lines[^1].Text);
    }

    private static void PortugueseSpeech()
    {
        var voice = SpeechEngine.Voices()[0];
        var samples = SpeechEngine.Render(voice, "Atenção, estou aqui.", 0, 0);
        CheckAudio(samples);
        var encoded = Audio(1, samples);
        Equal(true, encoded.Length < samples.Length / 4);
        CheckAudio(VoicePacket.Decode(encoded));
    }

    private static void CheckAudio(float[] samples)
    {
        Equal(true, samples.Length > SpeechFormat.SampleRate / 2);
        Equal(true, samples.Length <= SpeechFormat.MaxBytes / sizeof(short));
        Equal(true, Array.Exists(samples, sample => Math.Abs(sample) > 0.01f));
        Equal(true, Array.TrueForAll(samples, sample => Math.Abs(sample) <= 1));
    }

    private static void VoiceDelivery()
    {
        var ana = NewSession();
        var joao = NewSession();
        ana.Settings.Speak = true;
        ana.Settings.HearSelf = false;
        int received = 0;
        joao.SpeechReceived += (actor, _) => received += actor;
        ana.SpeechRequested += (id, message) =>
        {
            Equal("A câmera!", message);
            var protocol = new Protocol18();
            var audio = Audio(id, new float[2400]);
            var packet = (EventData)protocol.Deserialize(protocol.Serialize(Packet(1, audio)));
            joao.Receive(Packet(2, audio), 1, _ => true);
            Equal(0, received);
            joao.Receive(packet, 1, _ => true);
            joao.Receive(packet, 1, _ => true);
        };
        ana.Draft = "A câmera!";
        ana.Submit(1, 0, payload =>
        {
            joao.Receive(Packet(1, payload), 0, _ => true);
            return true;
        });
        Equal(1, received);
    }

    private static void VoicePermissions()
    {
        var chat = NewSession();
        chat.SpeechRequested += (_, _) => throw new InvalidOperationException();
        chat.SpeechReceived += (_, _) => throw new InvalidOperationException();
        chat.Draft = "só texto";
        chat.Submit(2, 0, _ => true);
        var speech = Packet(1, new ChatPacket("mensagem", 12).Encode());
        var audio = Packet(1, Audio(12, new float[2400]));
        chat.Receive(audio, 0, _ => true);
        chat.Receive(speech, 0, _ => true);
        chat.Receive(audio, 1, _ => false);
        chat.Settings.Listen = false;
        chat.Receive(audio, 2, _ => true);
        chat.Receive(speech, 3, _ => true);
        chat.Settings.Listen = true;
        chat.Receive(audio, 25, _ => true);
        Equal(3, chat.History.Lines.Count);
    }

    private static void InvalidAudio()
    {
        var audio = Audio(1, new float[2400]);
        foreach (var invalid in new[] { new byte[8], audio[..^1], new byte[60001] })
        {
            try
            {
                VoicePacket.Decode(invalid);
                throw new InvalidOperationException("Áudio inválido aceito");
            }
            catch (System.IO.InvalidDataException)
            {
            }
        }
    }

    private static void MenuControls()
    {
        var settings = new VoiceSettings();
        var menu = new VoiceMenu(settings);
        menu.Move(-1);
        menu.Change(-1);
        Equal(false, settings.HearSelf);
        Equal(true, settings.Listen);
        menu.Move(-1);
        menu.Change(-1);
        Equal(false, settings.Listen);
        menu.Move(-1);
        menu.Change(1);
        Equal(true, settings.Speak);
        menu.Move(-1);
        for (int i = 0; i < 12; i++)
            menu.Change(-1);
        Equal(0, settings.Volume);
        menu.Move(-1);
        menu.Change(1);
        Equal(1, settings.Pitch);
        menu.Move(-1);
        menu.Change(-1);
        Equal(-1, settings.Speed);
        menu.Move(-1);
        Equal(0, menu.Selection);
    }

    private static void SavedVoice()
    {
        var settings = new VoiceSettings { Voice = "voz removida" };
        var menu = new VoiceMenu(settings);
        var fallback = menu.SelectedVoiceAsync().GetAwaiter().GetResult();
        Equal(SpeechEngine.Voices()[0].Name, fallback?.Name);
        menu.Change(1);
        var restored = new VoiceMenu(settings).SelectedVoiceAsync().GetAwaiter().GetResult();
        Equal(settings.Voice, restored?.Name);
    }

    private static void LongSpeech()
    {
        var samples = new float[SpeechFormat.MaxBytes / 2];
        for (int i = 0; i < samples.Length; i++)
            samples[i] = 0.3f * MathF.Sin(i * 0.05f);
        byte[] audio = Audio(3, samples);
        var protocol = new Protocol18();
        var received = (EventData)protocol.Deserialize(protocol.Serialize(Packet(1, audio)));
        Equal(samples.Length, VoicePacket.Decode((byte[])received.CustomData).Length);
    }
}
