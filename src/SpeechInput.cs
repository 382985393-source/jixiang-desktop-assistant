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
        string originalSpeech,heldFinal;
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
            var corrected=profiles.Options.Correct(text);
            Input.Text=corrected;
            bool changed=corrected!=text;
            originalSpeech=changed?text:null;
            Visible(Btn("Original"),changed);Visible(Btn("Sample"),!changed);Visible(Btn("Sample2"),!changed&&target.Practice);
            Status(changed?Ui.Pick("已应用听写词表，可恢复原文。","Glossary applied. You can restore the original."):Ui.T("已转成文字，请核对后预览。"));
        }
    }
}
