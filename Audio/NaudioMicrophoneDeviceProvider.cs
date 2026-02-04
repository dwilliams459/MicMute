using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MicMute.Audio
{
    public sealed class NaudioMicrophoneDeviceProvider : IMicrophoneDeviceProvider, IDisposable
    {
        private readonly MMDeviceEnumerator enumerator;
        private readonly EndpointNotificationCallback callback;
        private bool disposed;

        public NaudioMicrophoneDeviceProvider()
        {
            enumerator = new MMDeviceEnumerator();
            callback = new EndpointNotificationCallback(this);
            enumerator.RegisterEndpointNotificationCallback(callback);
        }

        public event EventHandler? DevicesChanged;

        public IReadOnlyCollection<MicrophoneDeviceInfo> GetCaptureDevices()
        {
            ThrowIfDisposed();
            var devices = new List<MicrophoneDeviceInfo>();
            foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
            {
                using (device)
                {
                    devices.Add(new MicrophoneDeviceInfo(device.ID, device.FriendlyName));
                }
            }

            return devices;
        }

        public IMicrophoneDevice? GetDefaultCaptureDevice()
        {
            ThrowIfDisposed();
            try
            {
                var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
                return device != null ? new NaudioMicrophoneDevice(device) : null;
            }
            catch
            {
                return null;
            }
        }

        public IMicrophoneDevice? GetDevice(string id)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(id))
            {
                return GetDefaultCaptureDevice();
            }

            try
            {
                var device = enumerator.GetDevice(id);
                return device != null ? new NaudioMicrophoneDevice(device) : null;
            }
            catch
            {
                return null;
            }
        }

        private void RaiseDevicesChanged()
        {
            DevicesChanged?.Invoke(this, EventArgs.Empty);
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(NaudioMicrophoneDeviceProvider));
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            enumerator.UnregisterEndpointNotificationCallback(callback);
            enumerator.Dispose();
            GC.SuppressFinalize(this);
        }

        private sealed class EndpointNotificationCallback : IMMNotificationClient
        {
            private readonly NaudioMicrophoneDeviceProvider provider;

            public EndpointNotificationCallback(NaudioMicrophoneDeviceProvider provider)
            {
                this.provider = provider;
            }

            public void OnDeviceAdded(string pwstrDeviceId) => provider.RaiseDevicesChanged();

            public void OnDeviceRemoved(string pwstrDeviceId) => provider.RaiseDevicesChanged();

            public void OnDeviceStateChanged(string pwstrDeviceId, DeviceState dwNewState) => provider.RaiseDevicesChanged();

            public void OnDefaultDeviceChanged(DataFlow flow, Role role, string pwstrDefaultDeviceId)
            {
                if (flow == DataFlow.Capture)
                {
                    provider.RaiseDevicesChanged();
                }
            }

            public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
            {
            }
        }
    }

    internal sealed class NaudioMicrophoneDevice : IMicrophoneDevice
    {
        private readonly MMDevice device;
        private readonly AudioEndpointVolume endpointVolume;

        public NaudioMicrophoneDevice(MMDevice device)
        {
            this.device = device ?? throw new ArgumentNullException(nameof(device));
            endpointVolume = device.AudioEndpointVolume;
            endpointVolume.OnVolumeNotification += OnVolumeNotification;
        }

        public string Id => device.ID;

        public string FullName => device.FriendlyName;

        public bool IsMuted => endpointVolume.Mute;

        public event EventHandler<bool>? MuteStateChanged;

        public Task SetMuteAsync(bool mute)
        {
            endpointVolume.Mute = mute;
            return Task.CompletedTask;
        }

        public Task ToggleMuteAsync()
        {
            endpointVolume.Mute = !endpointVolume.Mute;
            return Task.CompletedTask;
        }

        private void OnVolumeNotification(AudioVolumeNotificationData data)
        {
            MuteStateChanged?.Invoke(this, data.Muted);
        }

        public void Dispose()
        {
            endpointVolume.OnVolumeNotification -= OnVolumeNotification;
            endpointVolume.Dispose();
            device.Dispose();
        }
    }
}
