using System.Collections.Generic;
using TruOS.TrubaseUI.Features.AppTheme;
using UnityEngine;

namespace TruOS.Features.AppData
{
    public partial class AppStaticData
    {
        [System.Serializable]
        public class Brand
        {
            [SerializeField] private SO_Brand[] _brands;
            public SO_Brand[] List => _brands;
        }
    }
}
