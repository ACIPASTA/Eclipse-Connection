using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;

namespace EclipseConnection
{
    [ComImport, Guid("DCB00000-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    internal interface INetworkListManager
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        IEnumNetworks GetNetworks(int flags);
    }

    [ComImport, Guid("DCB00003-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    internal interface IEnumNetworks
    {
        [PreserveSig]
        int NewEnum(out IntPtr value);

        [PreserveSig]
        int Next(int count, [MarshalAs(UnmanagedType.Interface)] out INetwork item, out int fetched);
    }

    [ComImport, Guid("DCB00002-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    internal interface INetwork
    {
        [return: MarshalAs(UnmanagedType.BStr)]
        string GetName();

        void SetName([MarshalAs(UnmanagedType.BStr)] string name);

        [return: MarshalAs(UnmanagedType.BStr)]
        string GetDescription();

        void SetDescription([MarshalAs(UnmanagedType.BStr)] string description);

        Guid GetNetworkId();

        int GetDomainType();

        [return: MarshalAs(UnmanagedType.IUnknown)]
        object GetNetworkConnections();

        void GetTimeCreatedAndConnected(out uint createdLow, out uint createdHigh, out uint connectedLow, out uint connectedHigh);

        bool IsConnectedToInternet { [return: MarshalAs(UnmanagedType.VariantBool)] get; }

        bool IsConnected { [return: MarshalAs(UnmanagedType.VariantBool)] get; }

        int GetConnectivity();

        int GetCategory();
    }

    internal sealed class NetInfo
    {
        public string Id = "";
        public string Name = "";
        public int Category = -1;

        public bool IsPublic
        {
            get { return Category == 0; }
        }

        public bool Known
        {
            get { return Id.Length > 0; }
        }
    }

    internal static class NetIdentity
    {
        static readonly Guid ManagerClass = new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B");

        [DllImport("iphlpapi.dll", ExactSpelling = true)]
        static extern int SendARP(uint destination, uint source, byte[] mac, ref int length);

        public static Func<NetInfo> Probe = Detect;

        public static NetInfo Current()
        {
            try
            {
                NetInfo n = Probe();
                return n ?? new NetInfo();
            }
            catch (Exception)
            {
                return new NetInfo();
            }
        }

        static NetInfo Detect()
        {
            NetInfo n = FromManager();
            if (n == null || !n.Known) n = FromGateway();
            return n ?? new NetInfo();
        }

        static NetInfo FromManager()
        {
            object instance = null;
            try
            {
                Type type = Type.GetTypeFromCLSID(ManagerClass, false);
                if (type == null) return null;
                instance = Activator.CreateInstance(type);
                INetworkListManager manager = (INetworkListManager)instance;
                IEnumNetworks list = manager.GetNetworks(1);
                NetInfo first = null;
                NetInfo online = null;
                for (int i = 0; i < 32; i++)
                {
                    INetwork item;
                    int fetched;
                    if (list.Next(1, out item, out fetched) != 0 || fetched != 1 || item == null) break;
                    try
                    {
                        NetInfo n = new NetInfo();
                        n.Id = "nlm:" + item.GetNetworkId().ToString("N");
                        n.Name = Tidy(item.GetName());
                        n.Category = item.GetCategory();
                        if (first == null) first = n;
                        if (online == null && item.IsConnectedToInternet) online = n;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(item);
                    }
                }
                Marshal.ReleaseComObject(list);
                return online ?? first;
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                if (instance != null && Marshal.IsComObject(instance)) Marshal.ReleaseComObject(instance);
            }
        }

        static string Tidy(string name)
        {
            string s = (name ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace('|', ' ').Trim();
            return s.Length > 64 ? s.Substring(0, 64) : s;
        }

        public static IPAddress Gateway()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    foreach (GatewayIPAddressInformation g in ni.GetIPProperties().GatewayAddresses)
                    {
                        if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) return g.Address;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        static NetInfo FromGateway()
        {
            IPAddress gw = Gateway();
            if (gw == null) return null;
            NetInfo n = new NetInfo();
            n.Name = Lang.F("net.gateway", gw.ToString());
            try
            {
                byte[] mac = new byte[8];
                int len = mac.Length;
                uint dest = BitConverter.ToUInt32(gw.GetAddressBytes(), 0);
                if (SendARP(dest, 0, mac, ref len) == 0 && len >= 6) n.Id = "gw:" + Bin.Hex(mac, 0, 6);
            }
            catch (Exception)
            {
            }
            if (n.Id.Length == 0) n.Id = "gw:" + gw.ToString();
            return n;
        }
    }

    internal static class NetworkProfiles
    {
        public static bool Apply(AppConfig cfg, NetInfo net)
        {
            if (cfg == null || !cfg.Profiles || net == null || !net.Known) return false;
            bool chosenHere = cfg.StrategyNet.Length == 0 || string.Equals(cfg.StrategyNet, net.Id, StringComparison.OrdinalIgnoreCase);
            NetworkProfile p = cfg.NetworkFor(net.Id);
            bool switched = false;
            if (!chosenHere) cfg.Soft = p != null ? p.Soft : "";
            if (!chosenHere && p != null && Strategy.Known(p.Strategy))
            {
                switched = !string.Equals(cfg.Strategy, p.Strategy, StringComparison.OrdinalIgnoreCase);
                cfg.Strategy = p.Strategy;
                cfg.Best = p.Best;
                cfg.Tested = p.Tested;
                cfg.Baseline = p.Baseline;
                cfg.Tests = TestRecord.Copy(p.Tests);
            }
            Record(cfg, net);
            return switched;
        }

        public static void Record(AppConfig cfg, NetInfo net)
        {
            if (cfg == null || !cfg.Profiles || net == null || !net.Known) return;
            NetworkProfile p = cfg.NetworkFor(net.Id);
            if (p == null)
            {
                p = new NetworkProfile();
                p.Id = net.Id;
            }
            else
            {
                cfg.Networks.Remove(p);
            }
            cfg.Networks.Insert(0, p);
            if (cfg.Networks.Count > AppConfig.MaxNetworks) cfg.Networks.RemoveRange(AppConfig.MaxNetworks, cfg.Networks.Count - AppConfig.MaxNetworks);
            if (net.Name.Length > 0) p.Name = net.Name;
            p.Strategy = cfg.Strategy;
            p.Best = cfg.Best;
            p.Tested = cfg.Tested;
            p.Baseline = cfg.Baseline;
            p.Soft = cfg.Soft;
            p.Tests = TestRecord.Copy(cfg.Tests);
            p.Seen = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            cfg.StrategyNet = net.Id;
        }

        public static void CopyState(AppConfig from, AppConfig to)
        {
            to.Strategy = from.Strategy;
            to.StrategyNet = from.StrategyNet;
            to.Best = from.Best;
            to.Tested = from.Tested;
            to.Baseline = from.Baseline;
            to.Soft = from.Soft;
            to.Tests = TestRecord.Copy(from.Tests);
            to.Networks = new List<NetworkProfile>();
            foreach (NetworkProfile n in from.Networks)
            {
                NetworkProfile c = new NetworkProfile();
                c.Id = n.Id;
                c.Name = n.Name;
                c.Strategy = n.Strategy;
                c.Best = n.Best;
                c.Tested = n.Tested;
                c.Baseline = n.Baseline;
                c.Soft = n.Soft;
                c.Seen = n.Seen;
                c.Tests = TestRecord.Copy(n.Tests);
                to.Networks.Add(c);
            }
        }
    }

    internal sealed class NetWatch : IDisposable
    {
        readonly Action changed;
        readonly Timer timer;
        readonly NetworkAddressChangedEventHandler handler;
        volatile bool disposed;

        public NetWatch(Action changed)
        {
            this.changed = changed;
            timer = new Timer(Fire, null, Timeout.Infinite, Timeout.Infinite);
            handler = delegate { Kick(); };
            NetworkChange.NetworkAddressChanged += handler;
        }

        void Kick()
        {
            if (disposed) return;
            try
            {
                timer.Change(3000, Timeout.Infinite);
            }
            catch (ObjectDisposedException)
            {
            }
        }

        void Fire(object state)
        {
            if (disposed) return;
            try
            {
                changed();
            }
            catch (Exception ex)
            {
                Log.Write(ex.Message);
            }
        }

        public void Dispose()
        {
            disposed = true;
            NetworkChange.NetworkAddressChanged -= handler;
            timer.Dispose();
        }
    }
}
