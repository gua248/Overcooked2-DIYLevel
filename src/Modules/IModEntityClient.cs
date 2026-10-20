using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Team17.Online.Multiplayer.Messaging;

namespace OC2DIYLevel.Modules
{
    public interface IModEntityClient
    {
        Serialisable GetSerialisable();
    }
}
