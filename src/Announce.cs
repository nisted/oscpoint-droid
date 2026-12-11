using System;
using System.Runtime.InteropServices;

namespace OscpointDroid
{
    /// <summary>
    /// Announces this PowerPoint machine on the local network (DNS-SD over mDNS, what Apple calls Bonjour),
    /// as "_oscpoint-droid._udp" on the Droid's port, so the OSCPoint Rebel module can list it.
    /// Uses Windows' own DNS-SD service (dnsapi.dll, Windows 10 1809 and later): nothing to install.
    /// </summary>
    public sealed class Announce : IDisposable
    {
        public const string ServiceType = "_oscpoint-droid._udp.local";
        const uint DNS_QUERY_REQUEST_VERSION1 = 1;
        const uint DNS_REQUEST_PENDING = 9506;

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        delegate void RegisterComplete(uint status, IntPtr context, IntPtr instance);

        [StructLayout(LayoutKind.Sequential)]
        struct DNS_SERVICE_REGISTER_REQUEST
        {
            public uint Version;
            public uint InterfaceIndex;
            public IntPtr pServiceInstance;
            public IntPtr pRegisterCompletionCallback;
            public IntPtr pQueryContext;
            public IntPtr hCredentials;
            public int unicastEnabled;
        }

        [DllImport("dnsapi.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr DnsServiceConstructInstance(string serviceName, string hostName, IntPtr ip4, IntPtr ip6,
            ushort port, ushort priority, ushort weight, uint propertiesCount, string[] keys, string[] values);

        [DllImport("dnsapi.dll")]
        static extern uint DnsServiceRegister(ref DNS_SERVICE_REGISTER_REQUEST request, IntPtr cancel);

        [DllImport("dnsapi.dll")]
        static extern uint DnsServiceDeRegister(ref DNS_SERVICE_REGISTER_REQUEST request, IntPtr cancel);

        [DllImport("dnsapi.dll")]
        static extern void DnsServiceFreeInstance(IntPtr instance);

        IntPtr _instance = IntPtr.Zero;
        DNS_SERVICE_REGISTER_REQUEST _request;
        readonly RegisterComplete _callback; // kept alive for as long as Windows may call it
        bool _registered;

        public string Name { get; }

        public Announce(int port)
        {
            var computer = Environment.MachineName;
            Name = $"OSCPoint Droid on {computer}";
            _callback = (status, ctx, inst) =>
            {
                if (status == 0) Log.Write($"Announced on the network as \"{Name}\" ({ServiceType}, port {port})");
                else Log.Write($"Network announce finished with status {status}");
                if (inst != IntPtr.Zero) DnsServiceFreeInstance(inst);
            };
            try
            {
                _instance = DnsServiceConstructInstance($"{Name}.{ServiceType}", $"{computer}.local", IntPtr.Zero, IntPtr.Zero,
                    (ushort)port, 0, 0, 1, new[] { "app" }, new[] { "OSCPoint Droid " + HelperContext.Version });
                if (_instance == IntPtr.Zero)
                {
                    Log.Write("Network announce: Windows couldn't build the announcement");
                    return;
                }
                _request = new DNS_SERVICE_REGISTER_REQUEST
                {
                    Version = DNS_QUERY_REQUEST_VERSION1,
                    InterfaceIndex = 0, // every network
                    pServiceInstance = _instance,
                    pRegisterCompletionCallback = Marshal.GetFunctionPointerForDelegate(_callback),
                };
                uint r = DnsServiceRegister(ref _request, IntPtr.Zero);
                _registered = r == DNS_REQUEST_PENDING || r == 0;
                if (!_registered) Log.Write($"Network announce: Windows refused (code {r})");
            }
            catch (EntryPointNotFoundException)
            {
                Log.Write("Network announce: this Windows is too old (needs Windows 10 1809 or later); type the IP in Companion instead");
            }
            catch (Exception ex)
            {
                Log.Write("Network announce failed: " + ex.Message);
            }
        }

        public void Dispose()
        {
            try
            {
                if (_registered) DnsServiceDeRegister(ref _request, IntPtr.Zero);
            }
            catch (Exception ex) { Log.Write("Network announce: stop failed: " + ex.Message); }
            _registered = false;
            // the instance is freed by Windows' completion callbacks; leaving it is harmless at exit
        }
    }
}
