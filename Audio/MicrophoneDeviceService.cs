using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MicMute.Audio
{
    public sealed record MicrophoneDeviceInfo(string Id, string Name);

    public interface IMicrophoneDevice : IDisposable
    {
        string Id { get; }
        string FullName { get; }
        bool IsMuted { get; }
        event EventHandler<bool> MuteStateChanged;
        Task ToggleMuteAsync();
        Task SetMuteAsync(bool mute);
    }

    public interface IMicrophoneDeviceProvider
    {
        IReadOnlyCollection<MicrophoneDeviceInfo> GetCaptureDevices();
        IMicrophoneDevice? GetDefaultCaptureDevice();
        IMicrophoneDevice? GetDevice(string id);
        event EventHandler? DevicesChanged;
    }

    public class MicrophoneDeviceService : IDisposable
    {
        private readonly IMicrophoneDeviceProvider provider;
        private IMicrophoneDevice? selectedDevice;
        private bool disposed;

        public MicrophoneDeviceService(IMicrophoneDeviceProvider provider)
        {
            this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
            this.provider.DevicesChanged += OnDevicesChanged;
            SelectDevice(null);
        }

        public event EventHandler<IMicrophoneDevice?>? SelectedDeviceChanged;
        public event EventHandler<bool>? SelectedDeviceMuteStateChanged;

        public IMicrophoneDevice? SelectedDevice => selectedDevice;

        public void SelectDevice(string? deviceId)
        {
            ThrowIfDisposed();

            IMicrophoneDevice? device = !string.IsNullOrWhiteSpace(deviceId)
                ? provider.GetDevice(deviceId)
                : null;

            if (device == null)
            {
                device = provider.GetDefaultCaptureDevice();
            }

            AttachToDevice(device);
        }

        public void RefreshSelectedDevice()
        {
            ThrowIfDisposed();

            if (selectedDevice == null)
            {
                SelectDevice(null);
                return;
            }

            IMicrophoneDevice? refreshed = provider.GetDevice(selectedDevice.Id) ?? provider.GetDefaultCaptureDevice();
            AttachToDevice(refreshed);
        }

        public IReadOnlyCollection<MicrophoneDeviceInfo> GetCaptureDevices()
        {
            ThrowIfDisposed();
            return provider.GetCaptureDevices();
        }

        public Task ToggleMuteAsync()
        {
            ThrowIfDisposed();
            return selectedDevice != null
                ? selectedDevice.ToggleMuteAsync()
                : Task.CompletedTask;
        }

        public Task SetMuteAsync(bool mute)
        {
            ThrowIfDisposed();
            return selectedDevice != null
                ? selectedDevice.SetMuteAsync(mute)
                : Task.CompletedTask;
        }

        private void AttachToDevice(IMicrophoneDevice? device)
        {
            if (ReferenceEquals(device, selectedDevice))
            {
                device?.Dispose();
                return;
            }

            if (selectedDevice != null)
            {
                selectedDevice.MuteStateChanged -= OnMuteStateChanged;
                selectedDevice.Dispose();
            }

            selectedDevice = device;

            if (selectedDevice != null)
            {
                selectedDevice.MuteStateChanged += OnMuteStateChanged;
            }

            SelectedDeviceChanged?.Invoke(this, selectedDevice);
        }

        private void OnDevicesChanged(object? sender, EventArgs e)
        {
            RefreshSelectedDevice();
        }

        private void OnMuteStateChanged(object? sender, bool isMuted)
        {
            SelectedDeviceMuteStateChanged?.Invoke(this, isMuted);
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(MicrophoneDeviceService));
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            provider.DevicesChanged -= OnDevicesChanged;

            if (selectedDevice != null)
            {
                selectedDevice.MuteStateChanged -= OnMuteStateChanged;
                selectedDevice.Dispose();
                selectedDevice = null;
            }
        }
    }
}
