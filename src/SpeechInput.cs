using System;
using System.Text.RegularExpressions;

namespace Jixiang
{
    static class SpeechCorrection
    {
        public static bool IsUncertain(string text) {
            return Regex.IsMatch(text,@"(?i)不要|先别|别点|等一下|算了|改成|改为|不是|不对|不勾|暂停|\b(no|not|never|don.t|instead|wait|correction|stop|cancel)\b");
        }
    }
    sealed partial class Shell
    {
        string heldFinal;
        bool holding;
        float heldScore;
        void ReleaseF8() {
            holding=false;
            if(nativeCapture){FinishNative();return;}
            if(preparing){EndSpeech();Status(Ui.Pick("释放过早，未启动识别。","Released before recognition was ready."));return;}
            try {if(speech!=null)speech.RecognizeAsyncStop();}
            catch(InvalidOperationException){EndSpeech();Status(Ui.T("已停止收音。"));}
        }
        internal void PutDictation(string text) {
            choices=null;ResetPlan();draftText.Set(profiles.Options,text);DraftStatus();
            Status(Ui.Pick("已存入草稿。点「草稿」核对、编辑或复制。","Open Draft to review, edit or copy."));
        }
    }
}
