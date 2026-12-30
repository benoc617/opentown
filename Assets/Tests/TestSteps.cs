using NUnit.Framework;
using UnityEngine;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        // At four times speed one slow frame, as when several editors share the machine, moves the game a third
        // of a second at once: cars overshoot and miss their marks. A loaded run goes slower instead.
        [SetUp]
        public void ShortSteps() => Time.maximumDeltaTime = 0.1f;

        [TearDown]
        public void LongStepsAgain() => Time.maximumDeltaTime = 1 / 3f;
    }
}
