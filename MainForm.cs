using MicMute.Audio;
using Microsoft.Win32;
using Shortcut;
using Shortcut.Forms;
using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace MicMute
{
    public partial class MainForm : Form
    {
        const string DEFAULT_RECORDING_DEVICE = "Default recording device";
        private readonly NaudioMicrophoneDeviceProvider deviceProvider;
        private readonly MicrophoneDeviceService deviceService;
        private readonly HotkeyBinder hotkeyBinder = new HotkeyBinder();
        private readonly RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\MicMute");

        // toggle
        private readonly string registryKeyName = "Hotkey";
        private Hotkey? hotkey;

        // mute
        private readonly string registryKeyMute = "HotkeyMute";
        private Hotkey? muteHotkey;

        // unmute
        private readonly string registryKeyUnmute = "HotkeyUnmute";
        private Hotkey? unMuteHotkey;

        private readonly string registryDeviceId = "DeviceId";
        private readonly string registryDeviceName = "DeviceName";

        private string selectedDeviceId = string.Empty;
        private string selectedDeviceName = DEFAULT_RECORDING_DEVICE;
        private MicSelectorForm? micSelectorForm;
        private readonly HotkeyConverter hotkeyConverter = new HotkeyConverter();

        enum MicStatus
        {
            Initial, On, Off, Error
        }
        private MicStatus currentStatus;

        private bool myVisible;
        public bool MyVisible
        {
            get { return myVisible; }
            set { myVisible = value; Visible = value; }
        }

        Icon iconOff = Properties.Resources.off;
        Icon iconOn = Properties.Resources.on;
        Icon iconError = Properties.Resources.error;

        public MainForm()
        {
            InitializeComponent();
            deviceProvider = new NaudioMicrophoneDeviceProvider();
            deviceService = new MicrophoneDeviceService(deviceProvider);
            deviceService.SelectedDeviceChanged += DeviceService_SelectedDeviceChanged;
            deviceService.SelectedDeviceMuteStateChanged += DeviceService_SelectedDeviceMuteStateChanged;
            AttachHotkeyTextBoxHandlers();
        }

        private void DeviceService_SelectedDeviceChanged(object? sender, IMicrophoneDevice? device)
        {
            UpdateStatus(device);
        }

        private void DeviceService_SelectedDeviceMuteStateChanged(object? sender, bool isMuted)
        {
            UpdateStatus(deviceService.SelectedDevice);
        }

        private void MyHide()
        {
            ShowInTaskbar = false;
            Location = new Point(-10000, -10000);
            MyVisible = false;
        }

        private void MyShow()
        {
            MyVisible = true;
            ShowInTaskbar = true;
            CenterToScreen();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            MyHide();
            selectedDeviceId = registryKey.GetValue(registryDeviceId) as string ?? string.Empty;
            selectedDeviceName = registryKey.GetValue(registryDeviceName) as string ?? DEFAULT_RECORDING_DEVICE;

            UpdateSelectedDevice();

            hotkey = LoadHotkey(registryKeyName, CreateDefaultToggleHotkey, persistDefault: true);
            BindHotkey(hotkey, ToggleMicStatus);

            muteHotkey = LoadHotkey(registryKeyMute);
            BindHotkey(muteHotkey, MuteMicStatus);

            unMuteHotkey = LoadHotkey(registryKeyUnmute);
            BindHotkey(unMuteHotkey, UnMuteMicStatus);
        }

        public void UpdateSelectedDevice()
        {
            deviceService.SelectDevice(selectedDeviceId);
        }

        public void PlaySound(string relativePath)
        {
            string path = Path.Combine(Application.StartupPath, relativePath);
            if (File.Exists(path))
            {
                SoundPlayer simpleSound = new SoundPlayer(path);
                simpleSound.Play();
            }
        }

        public void UpdateStatus(IMicrophoneDevice? device)
        {
            if (device != null)
            {
                selectedDeviceName = device.FullName;
            }

            MicStatus newStatus = device == null ? MicStatus.Error : (device.IsMuted ? MicStatus.Off : MicStatus.On);
            bool playSound = currentStatus != MicStatus.Initial && currentStatus != newStatus;
            currentStatus = newStatus;
            switch (currentStatus)
            {
                case MicStatus.On:
                    UpdateIcon(iconOn, device?.FullName ?? selectedDeviceName ?? DEFAULT_RECORDING_DEVICE);
                    if (playSound) PlaySound("on.wav");
                    break;
                case MicStatus.Off:
                    UpdateIcon(iconOff, device?.FullName ?? selectedDeviceName ?? DEFAULT_RECORDING_DEVICE);
                    if (playSound) PlaySound("off.wav");
                    break;
                case MicStatus.Error:
                    UpdateIcon(iconError, "< No device >");
                    if (playSound) PlaySound("error.wav");
                    break;
            }
        }
        private void UpdateIcon(Icon icon, string tooltipText)
        {
            var caption = tooltipText ?? string.Empty;
            this.icon.Icon = icon;
            this.icon.Text = caption.Substring(0, Math.Min(caption.Length, 63));
        }

        public async void ToggleMicStatus()
        {
            await deviceService.ToggleMuteAsync();
        }

        public async void MuteMicStatus()
        {
            await deviceService.SetMuteAsync(true);
        }

        public async void UnMuteMicStatus()
        {
            await deviceService.SetMuteAsync(false);
        }

        private void Icon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ToggleMicStatus();
            }
        }

        private void HotkeyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // toggle
            if (hotkey != null)
            {
                hotkeyTextBox.Hotkey = hotkey;
                if (hotkeyBinder.IsHotkeyAlreadyBound(hotkey)) hotkeyBinder.Unbind(hotkey);
            }

            // mute
            if (muteHotkey != null)
            {
                muteTextBox.Hotkey = muteHotkey;
                if (hotkeyBinder.IsHotkeyAlreadyBound(muteHotkey)) hotkeyBinder.Unbind(muteHotkey);
            }

            // unmute
            if (unMuteHotkey != null)
            {
                unmuteTextBox.Hotkey = unMuteHotkey;
                if (hotkeyBinder.IsHotkeyAlreadyBound(unMuteHotkey)) hotkeyBinder.Unbind(unMuteHotkey);
            }

            MyShow();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (MyVisible)
            {
                MyHide();
                e.Cancel = true;

                PersistHotkey(hotkeyTextBox.Hotkey, registryKeyName, ToggleMicStatus, out hotkey);
                PersistHotkey(muteTextBox.Hotkey, registryKeyMute, MuteMicStatus, out muteHotkey);
                PersistHotkey(unmuteTextBox.Hotkey, registryKeyUnmute, UnMuteMicStatus, out unMuteHotkey);
            }
        }

        private void ButtonReset_Click(object sender, EventArgs e)
        {
            hotkeyTextBox.Hotkey = null;
            hotkeyTextBox.Text = "None";
        }

        private void ButtonShiftPrtScn_Click(object sender, EventArgs e)
        {
            var hotkeyValue = CreateShiftPrintScreenHotkey();
            ApplyHotkeySelection(hotkeyTextBox, hotkeyValue);
        }

        private void muteReset_Click(object sender, EventArgs e)
        {
            muteTextBox.Hotkey = null;
            muteTextBox.Text = "None";
        }

        private void unmuteReset_Click(object sender, EventArgs e)
        {
            unmuteTextBox.Hotkey = null;
            unmuteTextBox.Text = "None";
        }

        private void ExitMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {
            micSelectorForm = new MicSelectorForm();
            ComboBox comboBox = micSelectorForm.cbMics;
            comboBox.Items.Clear();

            bool registryExists = false;

            ComboboxItem defaultItem = new ComboboxItem();
            defaultItem.Text = DEFAULT_RECORDING_DEVICE;
            defaultItem.deviceId = string.Empty;
            comboBox.Items.Add(defaultItem);

            if (string.IsNullOrEmpty(selectedDeviceId))
            {
                registryExists = true;
                comboBox.SelectedIndex = comboBox.Items.Count - 1;
            }

            foreach (var deviceInfo in deviceService.GetCaptureDevices())
            {
                ComboboxItem item = new ComboboxItem();
                item.Text = deviceInfo.Name;
                item.deviceId = deviceInfo.Id;
                comboBox.Items.Add(item);

                if (item.deviceId == selectedDeviceId)
                {
                    registryExists = true;
                    comboBox.SelectedIndex = comboBox.Items.Count - 1;
                }
            }

            if (!registryExists)
            {
                ComboboxItem item = new ComboboxItem();
                item.Text = "(unavailable) " + selectedDeviceName;
                item.deviceId = selectedDeviceId;
                comboBox.Items.Add(item);
                comboBox.SelectedIndex = comboBox.Items.Count - 1;
            }
            DialogResult result = micSelectorForm.ShowDialog();
            Console.WriteLine(result);
            if (comboBox.SelectedItem is not ComboboxItem selectedItem)
            {
                micSelectorForm.Dispose();
                return;
            }

            registryKey.SetValue(registryDeviceId, selectedItem.deviceId ?? string.Empty);
            registryKey.SetValue(registryDeviceName, selectedItem.Text);
            selectedDeviceName = selectedItem.Text;
            selectedDeviceId = selectedItem.deviceId ?? string.Empty;

            micSelectorForm.Dispose();

            UpdateSelectedDevice();
        }

        private void AttachHotkeyTextBoxHandlers()
        {
            AttachHotkeyHandlers(hotkeyTextBox);
            AttachHotkeyHandlers(muteTextBox);
            AttachHotkeyHandlers(unmuteTextBox);
        }

        private void AttachHotkeyHandlers(HotkeyTextBox textBox)
        {
            textBox.KeyDown += HotkeyTextBox_KeyDown;
            textBox.PreviewKeyDown += HotkeyTextBox_PreviewKeyDown;
        }

        private void HotkeyTextBox_PreviewKeyDown(object? sender, PreviewKeyDownEventArgs e)
        {
            if (e.KeyCode == Keys.PrintScreen || e.KeyCode == Keys.Snapshot)
            {
                e.IsInputKey = true;
            }
        }

        private void HotkeyTextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (sender is not HotkeyTextBox textBox)
            {
                return;
            }

            e.SuppressKeyPress = true;
            e.Handled = true;

            if (!TryCreateHotkeyFromKeyEvent(e, out var newHotkey) || newHotkey == null)
            {
                return;
            }

            ApplyHotkeySelection(textBox, newHotkey);
        }

        private void ApplyHotkeySelection(HotkeyTextBox textBox, Hotkey hotkeyValue)
        {
            textBox.Hotkey = hotkeyValue;
            textBox.Text = SerializeHotkey(hotkeyValue);
            textBox.SelectionStart = textBox.Text.Length;
        }

        private static bool TryCreateHotkeyFromKeyEvent(KeyEventArgs e, out Hotkey? newHotkey)
        {
            var key = e.KeyData & Keys.KeyCode;
            if (key == Keys.None || IsModifierKey(key))
            {
                newHotkey = null;
                return false;
            }

            var modifiers = Shortcut.Modifiers.None;
            if (e.Control) modifiers |= Shortcut.Modifiers.Control;
            if (e.Alt) modifiers |= Shortcut.Modifiers.Alt;
            if (e.Shift) modifiers |= Shortcut.Modifiers.Shift;
            if ((e.KeyData & Keys.LWin) == Keys.LWin || (e.KeyData & Keys.RWin) == Keys.RWin)
            {
                modifiers |= Shortcut.Modifiers.Win;
            }

            newHotkey = new Hotkey(modifiers, key);
            return true;
        }

        private static bool IsModifierKey(Keys key)
        {
            return key == Keys.ControlKey
                || key == Keys.Control
                || key == Keys.LControlKey
                || key == Keys.RControlKey
                || key == Keys.Menu
                || key == Keys.Alt
                || key == Keys.LMenu
                || key == Keys.RMenu
                || key == Keys.ShiftKey
                || key == Keys.Shift
                || key == Keys.LShiftKey
                || key == Keys.RShiftKey
                || key == Keys.LWin
                || key == Keys.RWin;
        }

        private Hotkey? LoadHotkey(string registryValueName, Func<Hotkey>? defaultFactory = null, bool persistDefault = false)
        {
            var storedValue = registryKey.GetValue(registryValueName) as string;
            var parsedHotkey = TryParseHotkey(storedValue);
            if (parsedHotkey != null)
            {
                return parsedHotkey;
            }

            if (defaultFactory == null)
            {
                return null;
            }

            var defaultHotkey = defaultFactory();
            if (persistDefault)
            {
                SaveHotkey(registryValueName, defaultHotkey);
            }

            return defaultHotkey;
        }

        private Hotkey? TryParseHotkey(string? serializedHotkey)
        {
            if (string.IsNullOrWhiteSpace(serializedHotkey))
            {
                return null;
            }

            try
            {
                return hotkeyConverter.ConvertFromInvariantString(serializedHotkey) as Hotkey
                    ?? hotkeyConverter.ConvertFromString(serializedHotkey) as Hotkey;
            }
            catch
            {
                return null;
            }
        }

        private void PersistHotkey(Hotkey? updatedHotkey, string registryValueName, Action callback, out Hotkey? field)
        {
            field = updatedHotkey;
            if (updatedHotkey == null)
            {
                registryKey.DeleteValue(registryValueName, false);
                return;
            }

            SaveHotkey(registryValueName, updatedHotkey);
            BindHotkey(updatedHotkey, callback);
        }

        private void SaveHotkey(string registryValueName, Hotkey hotkeyValue)
        {
            registryKey.SetValue(registryValueName, SerializeHotkey(hotkeyValue));
        }

        private string SerializeHotkey(Hotkey hotkeyValue)
        {
            return hotkeyConverter.ConvertToInvariantString(hotkeyValue)
                   ?? hotkeyValue.ToString()
                   ?? string.Empty;
        }

        private void BindHotkey(Hotkey? hotkeyValue, Action callback)
        {
            if (hotkeyValue == null)
            {
                return;
            }

            if (!hotkeyBinder.IsHotkeyAlreadyBound(hotkeyValue))
            {
                hotkeyBinder.Bind(hotkeyValue).To(callback);
            }
        }

        private static Hotkey CreateDefaultToggleHotkey()
        {
            return new Hotkey(Shortcut.Modifiers.None, Keys.Pause);
        }

        private static Hotkey CreateShiftPrintScreenHotkey()
        {
            return new Hotkey(Shortcut.Modifiers.Shift, Keys.PrintScreen);
        }
    }
}
