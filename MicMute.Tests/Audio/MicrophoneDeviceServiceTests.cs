using MicMute.Audio;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MicMute.Tests.Audio
{
    [TestClass]
    public class MicrophoneDeviceServiceTests
    {
        [TestMethod]
        public void SelectDevice_UsesMatchingDeviceAndRaisesEvent()
        {
            var provider = new FakeProvider();
            using var service = new MicrophoneDeviceService(provider);

            IMicrophoneDevice? observed = null;
            service.SelectedDeviceChanged += (_, device) => observed = device;

            service.SelectDevice(provider.SecondaryDeviceId);

            Assert.AreEqual(provider.SecondaryDeviceId, service.SelectedDevice?.Id);
            Assert.AreEqual(provider.SecondaryDeviceId, observed?.Id);
        }

        [TestMethod]
        public void SelectDevice_FallsBackToDefaultWhenDeviceMissing()
        {
            var provider = new FakeProvider();
            using var service = new MicrophoneDeviceService(provider);

            service.SelectDevice("missing-device-id");

            Assert.AreEqual(provider.DefaultDeviceId, service.SelectedDevice?.Id);
        }

        [TestMethod]
        public async Task ToggleMuteAsync_ForwardsToggleRequestToSelectedDevice()
        {
            var provider = new FakeProvider();
            using var service = new MicrophoneDeviceService(provider);

            await service.ToggleMuteAsync();

            Assert.IsTrue(provider.DefaultDeviceState.ToggleRequested);
        }

        private sealed class FakeProvider : IMicrophoneDeviceProvider
        {
            private readonly Dictionary<string, DeviceState> devices = new();

            public FakeProvider()
            {
                var defaultDevice = new DeviceState(Guid.NewGuid().ToString());
                var secondaryDevice = new DeviceState(Guid.NewGuid().ToString());
                devices[defaultDevice.Id] = defaultDevice;
                devices[secondaryDevice.Id] = secondaryDevice;
                DefaultDeviceId = defaultDevice.Id;
                SecondaryDeviceId = secondaryDevice.Id;
            }

            public string DefaultDeviceId { get; }
            public string SecondaryDeviceId { get; }

            public DeviceState DefaultDeviceState => devices[DefaultDeviceId];

            public event EventHandler? DevicesChanged
            {
                add { }
                remove { }
            }

            public IReadOnlyCollection<MicrophoneDeviceInfo> GetCaptureDevices()
            {
                var result = new List<MicrophoneDeviceInfo>();
                foreach (var device in devices.Values)
                {
                    result.Add(new MicrophoneDeviceInfo(device.Id, $"Device {device.Id}"));
                }

                return result;
            }

            public IMicrophoneDevice? GetDefaultCaptureDevice() => new FakeDeviceHandle(devices[DefaultDeviceId]);

            public IMicrophoneDevice? GetDevice(string id)
            {
                return devices.TryGetValue(id, out var device)
                    ? new FakeDeviceHandle(device)
                    : null;
            }
        }

        private sealed class DeviceState
        {
            public DeviceState(string id)
            {
                Id = id;
            }

            public string Id { get; }
            public bool IsMuted { get; set; }
            public bool ToggleRequested { get; set; }
        }

        private sealed class FakeDeviceHandle : IMicrophoneDevice
        {
            private readonly DeviceState state;

            public FakeDeviceHandle(DeviceState state)
            {
                this.state = state;
            }

            public string Id => state.Id;

            public string FullName => $"Device {state.Id}";

            public bool IsMuted => state.IsMuted;

            public event EventHandler<bool>? MuteStateChanged;

            public Task SetMuteAsync(bool mute)
            {
                state.IsMuted = mute;
                MuteStateChanged?.Invoke(this, mute);
                return Task.CompletedTask;
            }

            public Task ToggleMuteAsync()
            {
                state.ToggleRequested = true;
                state.IsMuted = !state.IsMuted;
                MuteStateChanged?.Invoke(this, state.IsMuted);
                return Task.CompletedTask;
            }

            public void Dispose()
            {
            }
        }
    }
}
