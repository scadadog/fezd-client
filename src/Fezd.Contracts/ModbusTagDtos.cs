using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fezd.Contracts
{
    public sealed class ModbusTagSpecDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("address")]
        public string Address { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }
    }

    public sealed class ModbusTagWriteItemDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("address")]
        public string Address { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("value")]
        public JsonElement Value { get; set; }
    }

    public sealed class ModbusTagReadRequestDto
    {
        [JsonPropertyName("host")]
        public string Host { get; set; }

        [JsonPropertyName("port")]
        public int Port { get; set; }

        [JsonPropertyName("unit")]
        public int Unit { get; set; }

        [JsonPropertyName("wordOrder")]
        public string WordOrder { get; set; }

        [JsonPropertyName("tags")]
        public List<ModbusTagSpecDto> Tags { get; set; } = new List<ModbusTagSpecDto>();
    }

    public sealed class ModbusTagWriteRequestDto
    {
        [JsonPropertyName("host")]
        public string Host { get; set; }

        [JsonPropertyName("port")]
        public int Port { get; set; }

        [JsonPropertyName("unit")]
        public int Unit { get; set; }

        [JsonPropertyName("wordOrder")]
        public string WordOrder { get; set; }

        [JsonPropertyName("tags")]
        public List<ModbusTagWriteItemDto> Tags { get; set; } = new List<ModbusTagWriteItemDto>();
    }

    public sealed class ModbusTagValueDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("address")]
        public string Address { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("error")]
        public string Error { get; set; }

        [JsonPropertyName("value")]
        public JsonElement Value { get; set; }
    }

    public sealed class ModbusTagReadResultDto
    {
        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("error")]
        public string Error { get; set; }

        [JsonPropertyName("host")]
        public string Host { get; set; }

        [JsonPropertyName("port")]
        public int Port { get; set; }

        [JsonPropertyName("unit")]
        public int Unit { get; set; }

        [JsonPropertyName("wordOrder")]
        public string WordOrder { get; set; }

        [JsonPropertyName("tags")]
        public List<ModbusTagValueDto> Tags { get; set; } = new List<ModbusTagValueDto>();
    }

    public sealed class ModbusTagWriteResultDto
    {
        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        [JsonPropertyName("error")]
        public string Error { get; set; }

        [JsonPropertyName("host")]
        public string Host { get; set; }

        [JsonPropertyName("port")]
        public int Port { get; set; }

        [JsonPropertyName("unit")]
        public int Unit { get; set; }

        [JsonPropertyName("wordOrder")]
        public string WordOrder { get; set; }

        [JsonPropertyName("tags")]
        public List<ModbusTagValueDto> Tags { get; set; } = new List<ModbusTagValueDto>();
    }
}
