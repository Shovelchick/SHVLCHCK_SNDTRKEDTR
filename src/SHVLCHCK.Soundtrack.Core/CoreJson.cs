// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Text.Json.Serialization;

namespace SHVLCHCK.Soundtrack.Core;

/// <summary>
/// JSON metadata generated at build time, so games published with trimming or Native AOT can read
/// genres, styles and projects.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    UseStringEnumConverter = true,
    IgnoreReadOnlyProperties = true,
    RespectRequiredConstructorParameters = true,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(Genre))]
[JsonSerializable(typeof(Style))]
[JsonSerializable(typeof(Project))]
[JsonSerializable(typeof(ArrangementInput))]
[JsonSerializable(typeof(StingerDefinition))]
internal sealed partial class CoreJson : JsonSerializerContext;
