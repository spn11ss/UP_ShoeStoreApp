using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStoreApp
{
    internal class Core
    {
        public static ShoeStoreDBEntities Context = new ShoeStoreDBEntities();
        public static Users CurrentUser { get; set; }
    }
}
