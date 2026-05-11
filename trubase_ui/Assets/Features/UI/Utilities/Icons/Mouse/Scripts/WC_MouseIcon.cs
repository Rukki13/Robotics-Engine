using UnityEngine;
using UnityEngine.UI;

namespace TruOS.Features.UI.Utilities.Icons.Mouse
{
    public class WC_MouseIcon : MonoBehaviour
    {
        [SerializeField] private Image _leftButton;
        [SerializeField] private Image _rightButton;
        [SerializeField] private Image _wheelButton;
        [SerializeField] private Image _body;

        /// <summary>
        /// Set the color of the mouse icon, with options to selectively apply the color to specific parts. 
        /// </summary>
        /// <param name="nonSelectedOpacity">
        ///     Non-selected parts will be colored with the same color but with this opacity. 
        /// </param>
        public void SetColorSelective(Color color, bool left, bool right, bool wheel, float nonSelectedOpacity = 0.5f)
        {
            _leftButton.color = left ? color : new(color.r, color.g, color.b, nonSelectedOpacity);
            _rightButton.color = right ? color : new(color.r, color.g, color.b, nonSelectedOpacity);
            _wheelButton.color = wheel ? color : new(color.r, color.g, color.b, nonSelectedOpacity);
            _body.color = new(color.r, color.g, color.b, nonSelectedOpacity);
        }

        public void SetColor(Color color)
        {
            _leftButton.color = color;
            _rightButton.color = color;
            _wheelButton.color = color;
            _body.color = color;
        }
    }
}