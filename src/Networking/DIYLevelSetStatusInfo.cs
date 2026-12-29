using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OC2DIYLevel.Networking
{
    public enum DIYLevelSetStatus : byte
    {
        Missing = 0,
        Installed = 1,
        DifferentUID = 2,
        Pending, // 仅在主机本地使用
        Timeout
    }

    public sealed class DIYLevelSetStatusInfo
    {
        public DIYLevelSetStatus Status = DIYLevelSetStatus.Pending;
        public string Version;
    }
}
