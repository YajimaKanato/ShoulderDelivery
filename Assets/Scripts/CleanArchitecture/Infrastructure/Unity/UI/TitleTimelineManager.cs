using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace ShoulderDelivery.Infrastructure
{
    /// <summary>タイトル演出とステージ選択への切り替えを管理するクラス</summary>
    [RequireComponent(typeof(PlayableDirector))]
    public class TitleTimelineManager : MonoBehaviour
    {
        [SerializeField] StageSelectView _stageSelectView;
        [SerializeField] GameObject _titleMenu;
        [SerializeField] GameObject _infoWindow;
        [SerializeField] GameObject _configWindow;
        [SerializeField] GameObject _configInfoPage;
        [SerializeField] GameObject _configVolumePage;
        [SerializeField] Button _configChange;
        [SerializeField] Slider _configBgm;
        [SerializeField] Slider _configSe;
        [SerializeField] CameraSensitivitySlider _configCamera;
        [SerializeField] Button _sensitivityCheckButton;
        [SerializeField] TitleCameraPreview _cameraPreview;
        [SerializeField] Button _stageSelectButton;
        [SerializeField] Button _infoButton;
        [SerializeField] Button _configButton;
        [SerializeField] Button _quitButton;
        [SerializeField] GameObject _quitConfirmation;
        [SerializeField] Button _cancelQuitButton;
        [SerializeField] Button _confirmQuitButton;
        [SerializeField] Button _backButton;
        [SerializeField] GameObject[] _titleObjects;
        [SerializeField] PlayableDirector _director;
        [SerializeField] TitleDancingCitizen _dancingCitizen;
        [SerializeField] int _enableHasInputFrame = 60;
        const double TIMELINEFPS = 60;

        Button _returnButton;
        bool _menuReady;
        bool _configShowsVolume;

        void Awake()
        {
            _stageSelectButton.onClick.AddListener(() =>
            {
                AudioPublisher.PlayEffect("SelectButton");
                OpenStageSelect();
            });
            _infoButton.onClick.AddListener(OpenInfo);
            _configButton.onClick.AddListener(OpenConfig);
            _quitButton.onClick.AddListener(OpenQuitConfirmation);
            _cancelQuitButton.onClick.AddListener(CancelQuit);
            _confirmQuitButton.onClick.AddListener(QuitGame);
            _configChange.onClick.AddListener(ToggleConfigPage);
            _sensitivityCheckButton.onClick.AddListener(OpenSensitivityCheck);
            _backButton.onClick.AddListener(CloseWindow);

            ButtonNavigationSound.Attach(_stageSelectButton);
            ButtonNavigationSound.Attach(_infoButton);
            ButtonNavigationSound.Attach(_configButton);
            ButtonNavigationSound.Attach(_quitButton);
            ButtonNavigationSound.Attach(_cancelQuitButton);
            ButtonNavigationSound.Attach(_confirmQuitButton);
            ButtonNavigationSound.Attach(_configChange);
            ButtonNavigationSound.Attach(_backButton);
            ButtonNavigationSound.Attach(_configBgm);
            ButtonNavigationSound.Attach(_configSe);
            ButtonNavigationSound.Attach(_configCamera);
            ButtonNavigationSound.Attach(_sensitivityCheckButton);
        }

        void Start()
        {
            _configCamera.BindMenuInput(EventSystem.current?.currentInputModule as InputSystemUIInputModule
                ?? EventSystem.current?.GetComponent<InputSystemUIInputModule>());

            var audioManager = AudioManager.Current;
            if (audioManager == null) return;

            _configBgm.SetValueWithoutNotify(audioManager.BgmVolume);
            _configSe.SetValueWithoutNotify(audioManager.SeVolume);
            _configBgm.onValueChanged.AddListener(audioManager.SetBgmVolume);
            _configSe.onValueChanged.AddListener(audioManager.SetSeVolume);
        }

        /// <summary>イントロ終了後の状態からステージ選択を開始するメソッド</summary>
        public void StartFromStageSelect()
        {
            FinishIntro();
            OpenStageSelect();
        }

        private void LateUpdate()
        {
            if (!_menuReady)
            {
                if (HasTitleInput() || _director.time >= _director.duration - 0.0001)
                    FinishIntro();
                return;
            }

            if (!_titleMenu.activeInHierarchy) return;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected == _stageSelectButton.gameObject) SetQuitReturnButton(_stageSelectButton);
            else if (selected == _infoButton.gameObject) SetQuitReturnButton(_infoButton);
            else if (selected == _configButton.gameObject) SetQuitReturnButton(_configButton);
        }

        void SetQuitReturnButton(Button button)
        {
            var navigation = _quitButton.navigation;
            if (navigation.selectOnLeft == button) return;

            navigation.selectOnLeft = button;
            _quitButton.navigation = navigation;
        }

        void FinishIntro()
        {
            _director.Pause();
            _director.time = _director.duration;
            _director.Evaluate();
            // スキップでSignalを飛ばした場合も市民を出す
            _dancingCitizen?.Spawn();
            _menuReady = true;
            ShowTitle(_stageSelectButton);
        }

        /// <summary>タイトル画面でのボタン入力を取得するメソッド</summary>
        bool HasTitleInput()
        {
            return _director.time >= _enableHasInputFrame / TIMELINEFPS
                && (Keyboard.current?.anyKey.wasPressedThisFrame == true
                || Mouse.current?.leftButton.wasPressedThisFrame == true
                || Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true
                || Gamepad.current?.allControls.OfType<ButtonControl>().Any(button => button.wasPressedThisFrame) == true);
        }

        void OpenStageSelect()
        {
            OpenWindow(_stageSelectButton);
            _stageSelectView.OpenStageSelect(_backButton);
        }

        void OpenInfo()
        {
            AudioPublisher.PlayEffect("SelectButton");
            OpenWindow(_infoButton);
            _infoWindow.SetActive(true);
        }

        void OpenConfig()
        {
            AudioPublisher.PlayEffect("SelectButton");
            OpenWindow(_configButton);
            _configWindow.SetActive(true);
            ShowConfigPage(false);
        }

        void OpenQuitConfirmation()
        {
            AudioPublisher.PlayEffect("SelectButton");
            ClearSelection();
            _titleMenu.SetActive(false);
            _quitConfirmation.SetActive(true);
            _cancelQuitButton.Select();
        }

        void CancelQuit()
        {
            AudioPublisher.PlayEffect("BackButton");
            ClearSelection();
            _quitConfirmation.SetActive(false);
            ShowTitle(_quitButton);
        }

        void QuitGame()
        {
            if (!_quitConfirmation.activeInHierarchy) return;

            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ToggleConfigPage()
        {
            AudioPublisher.PlayEffect("SelectButton");
            ShowConfigPage(!_configShowsVolume);
        }

        void OpenSensitivityCheck()
        {
            AudioPublisher.PlayEffect("SelectButton");
            ClearSelection();
            _configWindow.SetActive(false);
            _backButton.navigation = new Navigation { mode = Navigation.Mode.Explicit };
            _backButton.Select();
            _cameraPreview.Begin();
        }

        void CloseSensitivityCheck()
        {
            AudioPublisher.PlayEffect("BackButton");
            _cameraPreview.End();
            _configWindow.SetActive(true);
            ShowConfigPage(true);
            _sensitivityCheckButton.Select();
        }

        void ShowConfigPage(bool showVolume)
        {
            _configShowsVolume = showVolume;
            _configInfoPage.SetActive(!showVolume);
            _configVolumePage.SetActive(showVolume);

            _configChange.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = _backButton,
                selectOnDown = showVolume ? _configBgm : null
            };
            _configBgm.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = _configChange,
                selectOnDown = _configSe
            };
            _configSe.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = _configBgm,
                selectOnDown = _configCamera
            };
            _configCamera.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = _configSe,
                selectOnDown = _sensitivityCheckButton
            };
            _sensitivityCheckButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = _configCamera,
                selectOnLeft = _backButton,
                selectOnDown = _configChange
            };
            _backButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnRight = _configChange
            };
        }

        void OpenWindow(Button from)
        {
            ClearSelection();
            _returnButton = from;
            _titleMenu.SetActive(false);
            foreach (var titleObject in _titleObjects)
                titleObject.SetActive(false);
            _backButton.navigation = Navigation.defaultNavigation;
            _backButton.gameObject.SetActive(true);
            _backButton.Select();
        }

        void CloseWindow()
        {
            if (_cameraPreview.IsPreviewing)
            {
                CloseSensitivityCheck();
                return;
            }

            if (!_stageSelectView.TryCloseStageSelect()) return;
            if (_configWindow.activeSelf) PlayerPrefs.Save();
            AudioPublisher.PlayEffect("BackButton");
            _infoWindow.SetActive(false);
            _configWindow.SetActive(false);
            ShowTitle(_returnButton);
        }

        void ShowTitle(Button focus)
        {
            _backButton.gameObject.SetActive(false);
            foreach (var titleObject in _titleObjects)
                titleObject.SetActive(true);
            _titleMenu.SetActive(true);
            focus.Select();
        }

        static void ClearSelection()
        {
            if (EventSystem.current is { } eventSystem)
                eventSystem.SetSelectedGameObject(null);
        }
    }
}
