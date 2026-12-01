using DG.Tweening;
using ShoulderDelivery.Adapter;
using TMPro;
using UnityEngine;

namespace ShoulderDelivery.Infrastructure
{
    public class InGameCountDownView : MonoBehaviour, IGameCountDownView
    {
        [SerializeField] TextMeshProUGUI _countDownText;
        [SerializeField] float _startAnnouncementLifeTime = 2f;

        Tween _countDownTween = null;
        int _lastCountDownNumber;

        /// <summary>参照がそろっているかを確認するためのプロパティ</summary>
        bool IsAssigned => _countDownText != null;

        private void Awake()
        {
            if (_countDownText == null)
                UILogger.LogNotAssigned(_countDownText);
        }

        public void ShowCountDown(CountDownViewModel viewModel)
        {
            if (!IsAssigned) return;
            var number = Mathf.Max(1, Mathf.CeilToInt(viewModel.RemainingSeconds));
            _countDownText.text = number.ToString();
            if (number == _lastCountDownNumber) return;

            _lastCountDownNumber = number;
            AudioPublisher.PlayEffect("CountDown");
        }

        public void ShowGameStart(GameStartViewModel viewModel)
        {
            if (!IsAssigned) return;

            if (_countDownTween != null && _countDownTween.IsActive())
            {
                _countDownTween.Kill();
                _countDownTween = null;
            }

            _lastCountDownNumber = 0;
            _countDownText.text = "START!";
            AudioPublisher.PlayEffect("StartAnounce");
            _countDownText.transform.localScale = Vector3.one;

            var sequence = DOTween.Sequence();
            sequence.Append(_countDownText.transform.DOScale(0, _startAnnouncementLifeTime).SetEase(Ease.InQuad));

            _countDownTween = sequence;
        }

        private void OnDestroy() => _countDownTween?.Kill();
    }
}
