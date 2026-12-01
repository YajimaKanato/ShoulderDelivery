using Cysharp.Threading.Tasks;
using ShoulderDelivery.Adapter;
using ShoulderDelivery.Infrastructure;
using ShoulderDelivery.UseCase;
using UnityEngine;

namespace ShoulderDelivery.CompositionRoot
{
    public class TitleCompositionRoot : MonoBehaviour
    {
        [SerializeField] StageSelectView _stageSelectView;
        [SerializeField] TitleTimelineManager _timelineManager;
        [SerializeField] AudioPublisher _bgmPublisher;
        TitleUseCase _titleUseCase;
        TitlePresenter _presenter;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _presenter = new TitlePresenter(_stageSelectView);
            _titleUseCase = new TitleUseCase(GameCompositionRoot.StageRepository, _presenter, GameCompositionRoot.StageClearStore);
            _stageSelectView.Initialize();
            _stageSelectView.InitializeSaveReset(ResetSave);
            _stageSelectView.OnStageSelected += _titleUseCase.SelectStage;
            _stageSelectView.OnStart += StartStage;
            _stageSelectView.OnOpenStageSelect += _titleUseCase.ShowStageList;
            if (StageManager.ConsumeOpenStageSelect())
                _timelineManager.StartFromStageSelect();
            _bgmPublisher?.PlayAudio();
        }

        bool ResetSave()
        {
            if (!_titleUseCase.TryResetSave()) return false;

            _presenter.CancelStageList();
            ReloadStageSelectAsync().Forget();
            return true;
        }

        async UniTask ReloadStageSelectAsync()
        {
            await UniTask.WhenAll(_stageSelectView.FadeOut(), AudioManager.FadeOutCurrentBgmAsync());
            if (this == null) return;
            await StageManager.LoadTitle(true);
        }

        /// <summary>選択中のステージを開始するメソッド</summary>
        async void StartStage()
        {
            var stageId = _titleUseCase.StartStage();
            if (!stageId.HasValue) return;

            _stageSelectView.ShowLoading();
            var lifetime = this.GetCancellationTokenOnDestroy();
            var cancelled = await UniTask.WhenAll(
                _stageSelectView.PlayStartSound(lifetime),
                _stageSelectView.FadeOut(lifetime),
                AudioManager.FadeOutCurrentBgmAsync()).SuppressCancellationThrow();
            if (cancelled || this == null) return;
            await StageManager.LoadStage(stageId.Value.Id);
        }

        private void OnDestroy()
        {
            _presenter?.CancelStageList();
            if (!_stageSelectView || _titleUseCase == null) return;
            _stageSelectView.OnStageSelected -= _titleUseCase.SelectStage;
            _stageSelectView.OnStart -= StartStage;
            _stageSelectView.OnOpenStageSelect -= _titleUseCase.ShowStageList;
        }
    }
}
