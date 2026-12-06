using System.Collections.Generic;
using ClaudeUtilisation.Core;
using Xunit;

namespace ClaudeUtilisation.Tests
{
    public class JsonTests
    {
        [Fact]
        public void ParsesNestedValues()
        {
            var o = Json.ParseObject("﻿{\"a\": 1.5, \"b\": [true, null, \"x\\n\\u00e9\"], \"c\": {\"d\": -2e3}}");
            Assert.Equal(1.5, o.GetDouble("a").Value);
            var b = (List<object>)o["b"];
            Assert.Equal(true, b[0]);
            Assert.Null(b[1]);
            Assert.Equal("x\né", b[2]);
            Assert.Equal(-2000.0, o.GetObject("c").GetDouble("d").Value);
        }

        [Fact]
        public void RoundTrips()
        {
            var o = new Dictionary<string, object> { ["s"] = "quote \" back \\ é", ["n"] = 42.25, ["t"] = true, ["z"] = null };
            var back = Json.ParseObject(Json.Serialize(o));
            Assert.Equal("quote \" back \\ é", back.GetString("s"));
            Assert.Equal(42.25, back.GetDouble("n").Value);
            Assert.True(back.GetBool("t"));
            Assert.Null(back["z"]);
        }

        [Fact]
        public void RejectsGarbage()
        {
            Assert.Throws<System.FormatException>(() => Json.Parse("{\"a\": }"));
            Assert.Throws<System.FormatException>(() => Json.Parse("[1, 2] x"));
        }
    }
}
