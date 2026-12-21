using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace HashCalculator;

public partial class Form1 : Form
{
    private static readonly string[] AlgorithmNames =
    {
        "MD5", "SHA-1", "SHA-256", "SHA-384", "SHA-512",
        "SHA3-256", "SHA3-512", "CRC32", "Adler32"
    };

    private static readonly Dictionary<string, Func<HashAlgorithm>> Algos = new()
    {
        ["MD5"]      = MD5.Create,
        ["SHA-1"]    = SHA1.Create,
        ["SHA-256"]  = SHA256.Create,
        ["SHA-384"]  = SHA384.Create,
        ["SHA-512"]  = SHA512.Create,
        ["SHA3-256"] = SHA3_256.Create,
        ["SHA3-512"] = SHA3_512.Create,
        ["CRC32"]    = () => new Crc32(),
        ["Adler32"]  = () => new Adler32(),
    };

    // ── Data Format ────────────────────────────────────────────────────
    private readonly GroupBox _grpFormat = new() { Text = "Data Format", Location = new Point(12, 12), Size = new Size(706, 56), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    private readonly RadioButton _rbText = new() { Text = "Text", Location = new Point(16, 24), AutoSize = true, Checked = true };
    private readonly RadioButton _rbHex = new() { Text = "Hex", Location = new Point(96, 24), AutoSize = true };
    private readonly RadioButton _rbFile = new() { Text = "File", Location = new Point(168, 24), AutoSize = true };

    // ── Data ───────────────────────────────────────────────────────────
    private readonly Panel _pnlInput = new() { Location = new Point(12, 74), Size = new Size(706, 96), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    private readonly TextBox _txtInput = new() { Location = new Point(0, 0), Size = new Size(706, 92), Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 10), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    private readonly TextBox _txtPath = new() { Location = new Point(0, 0), Size = new Size(604, 28), ReadOnly = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    private readonly Button _btnBrowse = new() { Text = "Browse…", Location = new Point(610, 0), Size = new Size(96, 28), Anchor = AnchorStyles.Top | AnchorStyles.Right };
    private readonly Label _lblFileHint = new() { Text = "…or drag a file onto this window", Location = new Point(0, 36), AutoSize = true, ForeColor = SystemColors.GrayText };

    // ── Hash Function ──────────────────────────────────────────────────
    private readonly GroupBox _grpHash = new() { Text = "Hash Function", Location = new Point(12, 178), Size = new Size(706, 190), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    private readonly CheckedListBox _clbAlgorithms = new() { Location = new Point(12, 24), Size = new Size(330, 156), CheckOnClick = true, BorderStyle = BorderStyle.FixedSingle };
    private readonly CheckBox _chkHmac = new() { Text = "HMAC", Location = new Point(360, 24), AutoSize = true };
    private readonly Label _lblKey = new() { Text = "Key:", Location = new Point(360, 56), AutoSize = true };
    private readonly TextBox _txtKey = new() { Location = new Point(400, 52), Size = new Size(290, 26), Enabled = false, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    private readonly Label _lblHmacHint = new() { Text = "Key is used as UTF-8 bytes. HMAC is unavailable for CRC32, Adler32 and SHA3.", Location = new Point(360, 88), Size = new Size(330, 60), ForeColor = SystemColors.GrayText };

    // ── Actions ────────────────────────────────────────────────────────
    private readonly Button _btnCalculate = new() { Text = "Calculate", Location = new Point(12, 376), Size = new Size(110, 32) };
    private readonly Button _btnCopyAll = new() { Text = "Copy All", Location = new Point(132, 376), Size = new Size(100, 32), Enabled = false };
    private readonly Button _btnClear = new() { Text = "Clear", Location = new Point(242, 376), Size = new Size(80, 32) };
    private readonly Label _lblStatus = new() { Location = new Point(334, 384), AutoSize = true, ForeColor = SystemColors.GrayText };

    // ── Results ────────────────────────────────────────────────────────
    private readonly ListView _lvResults = new()
    {
        Location = new Point(12, 420),
        Size = new Size(706, 208),
        View = View.Details,
        FullRowSelect = true,
        GridLines = true,
        HideSelection = false,
        Font = new Font("Consolas", 9.5f),
        Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
    };
    private readonly ColumnHeader _colAlgo = new() { Text = "Algorithm", Width = 130 };
    private readonly ColumnHeader _colHash = new() { Text = "Hash", Width = 556 };

    public Form1()
    {
        Text = "Hasher";
        ClientSize = new Size(730, 640);
        MinimumSize = new Size(600, 520);
        AllowDrop = true;
        AcceptButton = _btnCalculate;

        // Load the icon embedded in this assembly — works in dotnet run,
        // debug builds and the single-file published exe alike.
        try
        {
            using var s = typeof(Form1).Assembly.GetManifestResourceStream("icon.ico");
            if (s is not null) Icon = new Icon(s);
        }
        catch { /* fall back to default */ }

        _grpFormat.Controls.AddRange(new Control[] { _rbText, _rbHex, _rbFile });
        _pnlInput.Controls.AddRange(new Control[] { _txtInput, _txtPath, _btnBrowse, _lblFileHint });
        _grpHash.Controls.AddRange(new Control[] { _clbAlgorithms, _chkHmac, _lblKey, _txtKey, _lblHmacHint });
        _lvResults.Columns.AddRange(new ColumnHeader[] { _colAlgo, _colHash });

        Controls.AddRange(new Control[]
        {
            _grpFormat, _pnlInput, _grpHash,
            _btnCalculate, _btnCopyAll, _btnClear, _lblStatus, _lvResults
        });

        foreach (var name in AlgorithmNames) _clbAlgorithms.Items.Add(name);
        _clbAlgorithms.SetItemChecked(_clbAlgorithms.Items.IndexOf("SHA-256"), true);

        _rbText.CheckedChanged += (_, _) => UpdateInputMode();
        _rbHex.CheckedChanged += (_, _) => UpdateInputMode();
        _rbFile.CheckedChanged += (_, _) => UpdateInputMode();
        _chkHmac.CheckedChanged += (_, _) => _txtKey.Enabled = _chkHmac.Checked;

        _btnBrowse.Click += (_, _) => BrowseFile();
        _btnCalculate.Click += async (_, _) => await CalculateAsync();
        _btnCopyAll.Click += (_, _) => CopyAll();
        _btnClear.Click += (_, _) => ClearResults();
        _lvResults.DoubleClick += (_, _) => CopySelected();

        DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                e.Effect = DragDropEffects.Copy;
        };
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                _rbFile.Checked = true;
                _txtPath.Text = files[0];
            }
        };

        _lvResults.Resize += (_, _) =>
            _colHash.Width = Math.Max(100, _lvResults.ClientSize.Width - _colAlgo.Width - 4);

        UpdateInputMode();
    }

    // ── UI state ───────────────────────────────────────────────────────
    private void UpdateInputMode()
    {
        bool file = _rbFile.Checked;
        _txtInput.Visible = !file;
        _txtPath.Visible = file;
        _btnBrowse.Visible = file;
        _lblFileHint.Visible = file;
        _txtInput.PlaceholderText = _rbHex.Checked
            ? "Hex bytes, e.g. 48 65 6C 6C 6F"
            : "Type text (hashed as UTF-8)";
    }

    private void BrowseFile()
    {
        using var dlg = new OpenFileDialog { Title = "Select a file to hash", CheckFileExists = true };
        if (dlg.ShowDialog(this) == DialogResult.OK) _txtPath.Text = dlg.FileName;
    }

    private void SetBusy(bool busy, string? status)
    {
        _btnCalculate.Enabled = !busy;
        if (status is not null) _lblStatus.Text = status;
        UseWaitCursor = busy;
    }

    // ── Calculation ────────────────────────────────────────────────────
    private async Task CalculateAsync()
    {
        var selected = _clbAlgorithms.CheckedItems.Cast<string>().ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Select at least one hash function.", "Hasher",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        bool hmac = _chkHmac.Checked;
        byte[] key = Encoding.UTF8.GetBytes(_txtKey.Text);

        string path = _txtPath.Text.Trim();
        if (_rbFile.Checked && (path.Length == 0 || !File.Exists(path)))
        {
            MessageBox.Show(this, "Select an existing file.", "Hasher",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SetBusy(true, "Calculating…");
        var sw = Stopwatch.StartNew();
        try
        {
            List<(string Algorithm, string Hash)> results;
            if (_rbFile.Checked)
            {
                long size = new FileInfo(path).Length;
                results = await Task.Run(() => ComputeFile(path, selected, hmac, key));
                _lblStatus.Text = $"Done in {sw.Elapsed.TotalSeconds:0.00}s  ·  {FormatSize(size)}";
            }
            else
            {
                byte[] data = _rbHex.Checked
                    ? ParseHex(_txtInput.Text)
                    : Encoding.UTF8.GetBytes(_txtInput.Text);
                results = await Task.Run(() => ComputeBytes(data, selected, hmac, key));
                _lblStatus.Text = $"Done in {sw.Elapsed.TotalSeconds:0.00}s  ·  {FormatSize(data.Length)}";
            }
            ShowResults(results);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Hasher", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _lblStatus.Text = "Error";
        }
        finally
        {
            SetBusy(false, null);
        }
    }

    private static List<(string Algorithm, string Hash)> ComputeFile(
        string path, List<string> algorithms, bool hmac, byte[] key)
    {
        var items = algorithms.Select(name =>
        {
            var h = TryCreateHasher(name, hmac, key, out string? error);
            return (Name: name, Hasher: h, Error: error);
        }).ToList();

        // One read of the file feeds every selected algorithm.
        using (var stream = File.OpenRead(path))
        {
            var buffer = new byte[1 << 20];
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                foreach (var it in items)
                    it.Hasher?.TransformBlock(buffer, 0, read, null, 0);
        }

        var results = new List<(string, string)>(items.Count);
        foreach (var it in items)
        {
            if (it.Hasher is null)
            {
                results.Add((it.Name, $"(unavailable: {it.Error})"));
                continue;
            }
            it.Hasher.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            results.Add((it.Name, ToHex(it.Hasher.Hash)));
            it.Hasher.Dispose();
        }
        return results;
    }

    private static List<(string Algorithm, string Hash)> ComputeBytes(
        byte[] data, List<string> algorithms, bool hmac, byte[] key)
    {
        var results = new List<(string, string)>(algorithms.Count);
        foreach (var name in algorithms)
        {
            using var hasher = TryCreateHasher(name, hmac, key, out string? error);
            if (hasher is null)
            {
                results.Add((name, $"(unavailable: {error})"));
                continue;
            }
            results.Add((name, ToHex(hasher.ComputeHash(data))));
        }
        return results;
    }

    private static HashAlgorithm? TryCreateHasher(
        string name, bool hmac, byte[] key, out string? error)
    {
        error = null;
        try
        {
            if (hmac)
            {
                switch (name)
                {
                    case "MD5":     return new HMACMD5(key);
                    case "SHA-1":   return new HMACSHA1(key);
                    case "SHA-256": return new HMACSHA256(key);
                    case "SHA-384": return new HMACSHA384(key);
                    case "SHA-512": return new HMACSHA512(key);
                    default:
                        error = "HMAC not supported";
                        return null;
                }
            }
            return Algos[name]();
        }
        catch (PlatformNotSupportedException)
        {
            error = "not supported on this system";
            return null;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return null;
        }
    }

    private static string ToHex(byte[]? bytes) =>
        bytes is null ? string.Empty : Convert.ToHexString(bytes).ToLowerInvariant();

    private static byte[] ParseHex(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c) || c == ':' || c == '-' || c == ',') continue;
            sb.Append(c);
        }
        string s = sb.ToString();
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s[2..];
        if (s.Length % 2 != 0)
            throw new FormatException("Hex input must contain an even number of hex digits.");
        return s.Length == 0 ? Array.Empty<byte>() : Convert.FromHexString(s);
    }

    // ── Results helpers ────────────────────────────────────────────────
    private void ShowResults(List<(string Algorithm, string Hash)> results)
    {
        _lvResults.BeginUpdate();
        _lvResults.Items.Clear();
        foreach (var (algo, hash) in results)
        {
            var item = new ListViewItem(algo);
            item.SubItems.Add(hash);
            _lvResults.Items.Add(item);
        }
        _lvResults.EndUpdate();
        _btnCopyAll.Enabled = results.Count > 0;
    }

    private void CopySelected()
    {
        if (_lvResults.SelectedItems.Count == 0) return;
        var item = _lvResults.SelectedItems[0];
        if (item.SubItems.Count < 2) return;
        try
        {
            Clipboard.SetText(item.SubItems[1].Text);
            _lblStatus.Text = $"Copied {item.Text} hash";
        }
        catch { /* clipboard busy */ }
    }

    private void CopyAll()
    {
        if (_lvResults.Items.Count == 0) return;
        var sb = new StringBuilder();
        foreach (ListViewItem item in _lvResults.Items)
        {
            if (item.SubItems.Count < 2) continue;
            sb.Append(item.Text).Append(": ").AppendLine(item.SubItems[1].Text);
        }
        try
        {
            Clipboard.SetText(sb.ToString());
            _lblStatus.Text = "Copied all results";
        }
        catch { /* clipboard busy */ }
    }

    private void ClearResults()
    {
        _lvResults.Items.Clear();
        _btnCopyAll.Enabled = false;
        _lblStatus.Text = string.Empty;
    }

    private static string FormatSize(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double v = bytes;
        int i = 0;
        while (v >= 1024 && i < units.Length - 1) { v /= 1024; i++; }
        return i == 0 ? $"{v:0} {units[i]}" : $"{v:0.00} {units[i]}";
    }

    // ── Non-cryptographic checksums (not in .NET) ──────────────────────
    private sealed class Crc32 : HashAlgorithm
    {
        private static readonly uint[] Table = BuildTable();
        private uint _crc = 0xFFFFFFFFu;

        public Crc32() { HashSizeValue = 32; }

        public override void Initialize() => _crc = 0xFFFFFFFFu;

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            uint crc = _crc;
            for (int i = ibStart; i < ibStart + cbSize; i++)
                crc = Table[(crc ^ array[i]) & 0xFF] ^ (crc >> 8);
            _crc = crc;
        }

        protected override byte[] HashFinal()
        {
            uint final = _crc ^ 0xFFFFFFFFu;
            return new[]
            {
                (byte)(final >> 24), (byte)(final >> 16),
                (byte)(final >> 8),  (byte)final
            };
        }

        private static uint[] BuildTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                table[i] = c;
            }
            return table;
        }
    }

    private sealed class Adler32 : HashAlgorithm
    {
        private const uint Mod = 65521;
        private uint _a = 1, _b = 0;

        public Adler32() { HashSizeValue = 32; }

        public override void Initialize() { _a = 1; _b = 0; }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            uint a = _a, b = _b;
            for (int i = ibStart; i < ibStart + cbSize; i++)
            {
                a = (a + array[i]) % Mod;
                b = (b + a) % Mod;
            }
            _a = a; _b = b;
        }

        protected override byte[] HashFinal()
        {
            uint v = (_b << 16) | _a;
            return new[]
            {
                (byte)(v >> 24), (byte)(v >> 16),
                (byte)(v >> 8),  (byte)v
            };
        }
    }
}