using System.Buffers.Binary;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: ManagedArtifactInventory <managed-assembly-path>");
    return 2;
}

var path = Path.GetFullPath(args[0]);
using var stream = File.OpenRead(path);
using var pe = new PEReader(stream);
if (!pe.HasMetadata)
{
    Console.Error.WriteLine("Input PE has no CLI metadata.");
    return 3;
}

var metadata = pe.GetMetadataReader();
var typeNames = new Dictionary<TypeDefinitionHandle, string>();
var methodOwners = new Dictionary<MethodDefinitionHandle, string>();
var fieldOwners = new Dictionary<FieldDefinitionHandle, string>();
string TypeName(TypeDefinitionHandle handle)
{
    if (typeNames.TryGetValue(handle, out var cached)) return cached;
    var type = metadata.GetTypeDefinition(handle);
    var name = metadata.GetString(type.Name);
    var parent = type.GetDeclaringType();
    var full = !parent.IsNil
        ? $"{TypeName(parent)}+{name}"
        : string.IsNullOrEmpty(metadata.GetString(type.Namespace))
            ? name
            : $"{metadata.GetString(type.Namespace)}.{name}";
    typeNames[handle] = full;
    foreach (var method in type.GetMethods()) methodOwners[method] = full;
    foreach (var field in type.GetFields()) fieldOwners[field] = full;
    return full;
}
string TypeNameFromEntity(EntityHandle handle) => handle.Kind switch
{
    HandleKind.TypeDefinition => TypeName((TypeDefinitionHandle)handle),
    HandleKind.TypeReference => TypeReferenceName((TypeReferenceHandle)handle),
    HandleKind.TypeSpecification => $"<typespec:{MetadataTokens.GetToken(handle):x8}>",
    _ => $"<{handle.Kind}:{MetadataTokens.GetToken(handle):x8}>"
};
string TypeReferenceName(TypeReferenceHandle handle)
{
    var type = metadata.GetTypeReference(handle);
    var name = metadata.GetString(type.Name);
    var scope = type.ResolutionScope;
    if (scope.Kind == HandleKind.TypeReference) return $"{TypeReferenceName((TypeReferenceHandle)scope)}+{name}";
    var ns = metadata.GetString(type.Namespace);
    return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
}
string MethodName(EntityHandle handle)
{
    if (handle.Kind == HandleKind.MethodSpecification)
        return MethodName(metadata.GetMethodSpecification((MethodSpecificationHandle)handle).Method);
    if (handle.Kind == HandleKind.MethodDefinition)
    {
        var method = (MethodDefinitionHandle)handle;
        return $"{methodOwners.GetValueOrDefault(method, "<unknown-type>")}.{metadata.GetString(metadata.GetMethodDefinition(method).Name)}";
    }
    if (handle.Kind == HandleKind.MemberReference)
    {
        var member = metadata.GetMemberReference((MemberReferenceHandle)handle);
        return $"{TypeNameFromEntity(member.Parent)}.{metadata.GetString(member.Name)}";
    }
    return $"<{handle.Kind}:{MetadataTokens.GetToken(handle):x8}>";
}
string FieldName(EntityHandle handle)
{
    if (handle.Kind == HandleKind.FieldDefinition)
    {
        var field = (FieldDefinitionHandle)handle;
        return $"{fieldOwners.GetValueOrDefault(field, "<unknown-type>")}.{metadata.GetString(metadata.GetFieldDefinition(field).Name)}";
    }
    if (handle.Kind == HandleKind.MemberReference)
    {
        var member = metadata.GetMemberReference((MemberReferenceHandle)handle);
        return $"{TypeNameFromEntity(member.Parent)}.{metadata.GetString(member.Name)}";
    }
    return $"<{handle.Kind}:{MetadataTokens.GetToken(handle):x8}>";
}

var opcodes = typeof(OpCodes).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
    .Where(field => field.FieldType == typeof(OpCode))
    .Select(field => (OpCode)field.GetValue(null)!)
    .ToDictionary(opcode => unchecked((ushort)opcode.Value));
var matches = new List<object>();
foreach (var handle in metadata.TypeDefinitions)
{
    var typeName = TypeName(handle);
    if (typeName != "HeyClicky.Core.Browser.ClickyBrowserBridge"
        && !typeName.StartsWith("HeyClicky.Core.Browser.ClickyBrowserBridge+", StringComparison.Ordinal))
        continue;

    var definition = metadata.GetTypeDefinition(handle);
    var methods = new List<object>();
    foreach (var methodHandle in definition.GetMethods())
    {
        var method = metadata.GetMethodDefinition(methodHandle);
        var methodName = metadata.GetString(method.Name);
        var opcodeCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var calls = new List<string>();
        var fieldAccesses = new List<string>();
        var strings = new List<string>();
        var branches = new List<int>();
        var exceptions = new List<object>();
        var bodyLength = 0;
        var decodeStatus = "no-body";
        string? decodeError = null;
        var decodedInstructions = 0;
        if (method.RelativeVirtualAddress != 0)
        {
            try
            {
                var body = pe.GetMethodBody(method.RelativeVirtualAddress);
                var il = body.GetILBytes() ?? [];
                bodyLength = il.Length;
                decodeStatus = "decoding";
                foreach (var region in body.ExceptionRegions)
                    exceptions.Add(new { kind = region.Kind.ToString(), region.TryOffset, region.TryLength, region.HandlerOffset, region.HandlerLength, catchTypeToken = region.CatchType.IsNil ? 0 : MetadataTokens.GetToken(region.CatchType) });

                var cursor = 0;
                while (cursor < il.Length)
                {
                    var first = il[cursor++];
                    ushort key = first == 0xfe && cursor < il.Length ? (ushort)(0xfe00 | il[cursor++]) : first;
                    if (!opcodes.TryGetValue(key, out var opcode))
                    {
                        decodeStatus = "partial";
                        decodeError = $"Unknown opcode 0x{key:x4} at IL offset {cursor - 1}.";
                        break;
                    }
                    decodedInstructions++;
                    opcodeCounts[opcode.Name!] = opcodeCounts.GetValueOrDefault(opcode.Name!) + 1;
                    switch (opcode.OperandType)
                    {
                        case OperandType.InlineMethod:
                        case OperandType.InlineField:
                        case OperandType.InlineTok:
                        case OperandType.InlineType:
                        case OperandType.InlineSig:
                        case OperandType.InlineString:
                        {
                            var token = BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(cursor, 4));
                            if (opcode.OperandType == OperandType.InlineMethod) calls.Add(MethodName(MetadataTokens.EntityHandle(token)));
                            else if (opcode.OperandType == OperandType.InlineField) fieldAccesses.Add(FieldName(MetadataTokens.EntityHandle(token)));
                            else if (opcode.OperandType == OperandType.InlineString) strings.Add(metadata.GetUserString(MetadataTokens.UserStringHandle(token)));
                            cursor += 4;
                            break;
                        }
                        case OperandType.ShortInlineBrTarget:
                            branches.Add(cursor + 1 + unchecked((sbyte)il[cursor])); cursor += 1; break;
                        case OperandType.InlineBrTarget:
                            branches.Add(cursor + 4 + BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(cursor, 4))); cursor += 4; break;
                        case OperandType.InlineSwitch:
                        {
                            var count = BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(cursor, 4));
                            var tableEnd = cursor + 4 + 4 * count;
                            cursor += 4;
                            for (var i = 0; i < count; i++) branches.Add(tableEnd + BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(cursor + 4 * i, 4)));
                            cursor = tableEnd;
                            break;
                        }
                        case OperandType.ShortInlineI:
                        case OperandType.ShortInlineVar: cursor += 1; break;
                        case OperandType.InlineVar: cursor += 2; break;
                        case OperandType.InlineI:
                        case OperandType.ShortInlineR: cursor += 4; break;
                        case OperandType.InlineI8:
                        case OperandType.InlineR: cursor += 8; break;
                        case OperandType.InlineNone: break;
                        default: throw new InvalidDataException($"Unsupported IL operand {opcode.OperandType} in {typeName}.{methodName}.");
                    }
                }
                if (decodeStatus == "decoding") decodeStatus = cursor == il.Length ? "complete" : "partial";
            }
            catch (Exception ex) { decodeStatus = "error"; decodeError = ex.Message; }
        }
        methods.Add(new
        {
            name = methodName,
            token = $"0x{MetadataTokens.GetToken(methodHandle):x8}",
            rva = method.RelativeVirtualAddress,
            ilBytes = bodyLength,
            decodeStatus,
            decodedInstructions,
            decodeError,
            opcodeCounts,
            calls,
            fieldAccesses,
            strings,
            branches,
            exceptions
        });
    }
    matches.Add(new { type = typeName, token = $"0x{MetadataTokens.GetToken(handle):x8}", methods });
}

Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new
{
    artifact = path,
    sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),
    moduleVersionId = metadata.GetGuid(metadata.GetModuleDefinition().Mvid),
    matchedTypes = matches.Count,
    types = matches
}, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
return 0;
