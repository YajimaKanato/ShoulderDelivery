using ShoulderDelivery.Common;

namespace ShoulderDelivery.Infrastructure
{
    public sealed class StageBgmPublisher : AudioPublisher
    {
        public void PlayForStageHour(StageHour stageHour)
        {
            var clipName = stageHour switch
            {
                StageHour.Morning => "IngameMorningBGM",
                StageHour.Afternoon => "IngameAfternoonBGM",
                StageHour.Evening => "IngameEveningBGM",
                StageHour.Night => "IngameNightBGM",
                _ => null
            };

            if (clipName != null)
                PlayAudio(clipName, AudioType.LoopBGM);
        }
    }
}
