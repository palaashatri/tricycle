using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Tricycle.IO;
using Tricycle.Models.Templates;

namespace Tricycle.UI.Tests.Models
{
    [TestClass]
    public class JobTemplateSerializationTests
    {
        [TestMethod]
        public void DeserializesLegacyJsonWithoutTrimOrTags()
        {
            const string JSON = "{ \"format\": \"mkv\", \"video\": { \"format\": \"hevc\" } }";
            var serializer = new JsonSerializer();

            var template = serializer.Deserialize<JobTemplate>(JSON);

            Assert.IsNull(template.StartTime);
            Assert.IsNull(template.EndTime);
            Assert.IsNull(template.Tags);
        }

        [TestMethod]
        public void RoundTripsTrimAndTags()
        {
            var serializer = new JsonSerializer();
            var template = new JobTemplate()
            {
                StartTime = TimeSpan.FromSeconds(10),
                EndTime = TimeSpan.FromMinutes(2),
                Tags = new Dictionary<string, string>()
                {
                    { "title", "My Movie" },
                    { "artist", "Fred" }
                }
            };

            var result = serializer.Deserialize<JobTemplate>(serializer.Serialize(template));

            Assert.AreEqual(template.StartTime, result.StartTime);
            Assert.AreEqual(template.EndTime, result.EndTime);
            Assert.AreEqual("My Movie", result.Tags?["title"]);
            Assert.AreEqual("Fred", result.Tags?["artist"]);
        }
    }
}
