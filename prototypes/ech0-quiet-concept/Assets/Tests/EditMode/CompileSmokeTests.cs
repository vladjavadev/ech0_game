// PROTOTYPE - NOT FOR PRODUCTION
// Question: Do quiet rewards (secret passages, hidden artifacts, invisibility) make the player choose silence to explore and noise only deliberately?
// Date: 2026-12-04

using NUnit.Framework;
using UnityEngine;

namespace Ech0Prototype.Tests
{
    /// <summary>
    /// The CI compile check's one test. It runs only if every script in the project compiled, so a
    /// green run means the code builds; a compile error anywhere stops the test run and fails the job.
    /// </summary>
    public class CompileSmokeTests
    {
        [Test]
        public void ProjectCompiles_TestRunnerStarts()
        {
            // Arrange / Act: reaching this line means the project compiled and the runner started.
            bool started = Application.isEditor;

            // Assert
            Assert.IsTrue(started);
        }
    }
}
