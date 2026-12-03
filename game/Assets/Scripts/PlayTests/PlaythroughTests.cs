using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PixelVN.PlayTests
{
    /// <summary>
    /// 실제 장면을 띄워 버튼을 눌러 가며 본편을 처음부터 엔딩 하나까지 플레이한다.
    /// 대사창, 이름 입력, 건네주기, 선택지, 자동 저장, 불러오기가 이어져 돌아가는지 본다.
    /// </summary>
    public class PlaythroughTests
    {
        static bool Press(string buttonName)
        {
            var go = GameObject.Find(buttonName);
            if (go == null) return false;
            var button = go.GetComponent<Button>();
            if (button == null || !button.interactable) return false;
            button.onClick.Invoke();
            return true;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator MainStory_PlaysToTheEnd_ThenContinues()
        {
            Game.StorageOverride = new MemorySaveStorage();   // 실제 저장 폴더를 건드리지 않는다
            UI.DialogueView.NoDelays = true;                   // 넘김 텀·장 제목 카드 같은 기다림 없이
            yield return SceneManager.LoadSceneAsync("Main");
            var game = Object.FindAnyObjectByType<Game>();
            Assert.NotNull(game, "Main 장면에 Game이 없습니다");

            bool finished = false;
            game.Runner.Finished += () => finished = true;
            Assert.IsTrue(Press("New"), "타이틀의 '처음부터' 버튼을 누를 수 없습니다");

            float deadline = Time.realtimeSinceStartup + 900f;
            bool sawGive = false, sawName = false;
            string firstRoute = "";
            while (!finished && Time.realtimeSinceStartup < deadline)
            {
                if (firstRoute == "" && game.Runner.Engine != null) firstRoute = game.Runner.Engine.GetString("route");
                if (Press("OK")) sawName = true;                       // 이름 입력: 비워 두고 적는다
                else if (GameObject.Find("Confirm") != null)           // 건네주기: 첫 물건을 고르고 건넨다
                {
                    sawGive = true;
                    if (!Press("Confirm")) Press("Item0");
                }
                else if (!Press("Choice0")) game.Runner.OnScreenClicked();   // 선택지는 첫 번째, 아니면 다음 줄
                yield return null;
            }

            Assert.IsTrue(finished, "이야기가 끝나지 않았습니다");
            Assert.IsTrue(sawName, "이름 입력 창이 뜨지 않았습니다");
            Assert.IsTrue(sawGive, "건네주기 창이 뜨지 않았습니다");
            Assert.AreEqual(UI.NameInputView.DefaultName, game.State.playerName);
            Assert.IsTrue(game.State.Knows("arigatou"));
            Assert.IsFalse(game.State.Knows("yakusoku"));
            Assert.IsTrue(game.State.Knows("touban"));
            Assert.IsTrue(game.State.SlotExists(SaveNames.Auto), "자동 저장이 되어야 합니다");

            // 처음 화면으로 돌아왔다. 본편은 첫 선택지만 골라, 그때 가장 가까워진 사람의 루트에서 엔딩 하나에 닿았다
            Assert.AreEqual(1, game.State.meta.seenEndings.Count, "엔딩 하나를 봤어야 합니다");
            Assert.AreNotEqual("", firstRoute, "루트에 들어갔어야 합니다");
            Assert.AreNotEqual("true", firstRoute, "첫 선택지만 골라서는 진 루트에 닿지 않습니다");
            StringAssert.StartsWith(firstRoute == "haru" ? "H" : firstRoute == "yeoreum" ? "Y" : "G", game.State.meta.seenEndings[0]);

            // 엔딩 카드가 떠 있다. 닫으면 처음 화면으로 간다
            Assert.IsFalse(game.Runner.Running);
            Assert.IsTrue(Press("EndOK"), "엔딩 카드를 닫을 수 없습니다");
            yield return null;
            Assert.IsTrue(game.State.SlotExists(SaveNames.Branch), "갈림길 저장이 되어야 합니다");

            // '갈림길부터'를 누르면 흐름 지도가 열린다. 3장 끝의 갈림(누가 돌아올까)을 누르고 [여기서 다시]
            Assert.IsTrue(Press("Branch"), "'갈림길부터' 버튼을 누를 수 없습니다");
            yield return null;
            Assert.IsTrue(Press("Hit_d_lock"), "흐름 지도에 3장 끝의 갈림이 없습니다");
            yield return null;
            Assert.IsTrue(Press("Jump"), "[여기서 다시]가 없습니다");
            yield return null;
            yield return null;
            Assert.IsTrue(game.Runner.Running, "갈림길에서 이야기가 이어져야 합니다");
            Assert.IsTrue(game.State.HasItem("photo_festival") && game.State.HasItem("news_clip"), "갈림길의 선반에는 사진과 기사가 있어야 합니다");
            Assert.IsFalse(game.State.HasItem("wordbook_haru"), "돌려준 물건은 불러온 뒤에도 없어야 합니다");
            Assert.AreEqual(UI.NameInputView.DefaultName, game.State.playerName, "불러온 뒤에도 이름이 남아 있어야 합니다");
            Assert.AreEqual("", game.Runner.Engine.GetString("route"), "갈림길에서는 아직 루트를 고르지 않은 상태여야 합니다");
            // 3장 끝에는 고르는 줄이 없다. 같은 호감이니 같은 사람이 돌아와 같은 루트로 들어간다
            float until = Time.realtimeSinceStartup + 30f;
            while (game.Runner.Engine.GetString("route") == "" && Time.realtimeSinceStartup < until)
            {
                Assert.IsNull(GameObject.Find("Choice1"), "3장 끝에는 선택지가 없어야 합니다");
                game.Runner.OnScreenClicked();
                yield return null;
            }
            Assert.AreEqual(firstRoute, game.Runner.Engine.GetString("route"), "같은 호감이면 같은 사람이 돌아와야 합니다");

            Game.StorageOverride = null;
        }
    }
}
