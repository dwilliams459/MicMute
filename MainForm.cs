using MicMute.Audio;
using Microsoft.Win32;
using Shortcut;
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

            // toggle
            var hotkeyValue = registryKey.GetValue(registryKeyName) as string;
            if (!string.IsNullOrWhiteSpace(hotkeyValue))
            {
                var converter = new Shortcut.Forms.HotkeyConverter();
                if (converter.ConvertFromString(hotkeyValue) is Hotkey convertedHotkey)
                {
                    hotkey = convertedHotkey;
                    if (!hotkeyBinder.IsHotkeyAlreadyBound(hotkey))
                    {
                        hotkeyBinder.Bind(hotkey).To(ToggleMicStatus);
                    }
                }
            }

            // mute
            hotkeyValue = registryKey.GetValue(registryKeyMute) as string;
            if (!string.IsNullOrWhiteSpace(hotkeyValue))
            {
                var converter = new Shortcut.Forms.HotkeyConverter();
                if (converter.ConvertFromString(hotkeyValue) is Hotkey convertedMuteHotkey)
                {
                    muteHotkey = convertedMuteHotkey;
                    if (!hotkeyBinder.IsHotkeyAlreadyBound(muteHotkey))
                    {
                        hotkeyBinder.Bind(muteHotkey).To(MuteMicStatus);
                    }
                }
            }

            // unmute
            hotkeyValue = registryKey.GetValue(registryKeyUnmute) as string;
            if (!string.IsNullOrWhiteSpace(hotkeyValue))
            {
                var converter = new Shortcut.Forms.HotkeyConverter();
                if (converter.ConvertFromString(hotkeyValue) is Hotkey convertedUnmuteHotkey)
                {
                    unMuteHotkey = convertedUnmuteHotkey;
                    if (!hotkeyBinder.IsHotkeyAlreadyBound(unMuteHotkey))
                    {
                        hotkeyBinder.Bind(unMuteHotkey).To(UnMuteMicStatus);
                    }
                }
            }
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

                hotkey = hotkeyTextBox.Hotkey;

                if (hotkey == null)
                {
                    registryKey.DeleteValue(registryKeyName, false);
                }
                else
                {
                    if (!hotkeyBinder.IsHotkeyAlreadyBound(hotkey))
                    {
                        registryKey.SetValue(registryKeyName, hotkey);
                        if (!hotkeyBinder.IsHotkeyAlreadyBound(hotkey)) hotkeyBinder.Bind(hotkey).To(ToggleMicStatus);
                    }
                }

                muteHotkey = muteTextBox.Hotkey;

                if (muteHotkey == null)
                {
                    registryKey.DeleteValue(registryKeyMute, false);
                }
                else
                {
                    if (!hotkeyBinder.IsHotkeyAlreadyBound(muteHotkey))
                    {
                        registryKey.SetValue(registryKeyMute, muteHotkey);
                        if (!hotkeyBinder.IsHotkeyAlreadyBound(muteHotkey)) hotkeyBinder.Bind(muteHotkey).To(MuteMicStatus);
                    }
                }


                unMuteHotkey = unmuteTextBox.Hotkey;

                if (unMuteHotkey == null)
                {
                    registryKey.DeleteValue(registryKeyUnmute, false);
                }
                else
                {
                    if (!hotkeyBinder.IsHotkeyAlreadyBound(unMuteHotkey))
                    {
                        registryKey.SetValue(registryKeyUnmute, unMuteHotkey);
                        if (!hotkeyBinder.IsHotkeyAlreadyBound(unMuteHotkey)) hotkeyBinder.Bind(unMuteHotkey).To(UnMuteMicStatus);
                    }
                }

            }
        }

        private void ButtonReset_Click(object sender, EventArgs e)
        {
            hotkeyTextBox.Hotkey = null;
            hotkeyTextBox.Text = "None";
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
    }
}
