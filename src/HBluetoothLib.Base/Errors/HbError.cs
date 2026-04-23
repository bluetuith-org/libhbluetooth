using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HBluetoothLib.Base.Errors;

public unsafe struct HbError(HbErrorCategory category, uint code, string description)
    : IEquatable<HbError>
{
    private readonly HbErrorCategory _category = category;
    private readonly uint _code = code;

    private string _additionalInformation = "";

    public bool IsSuccess => _category == HbErrorCategory.None && _code == 0;

    public HbError WithAdditionalInformation(string additionalInformation)
    {
        _additionalInformation = additionalInformation;
        return this;
    }

    public HbError WithException(Exception ex)
    {
        if (ex == null)
        {
            return this;
        }

        _additionalInformation = ex.Message;

        return this;
    }

    public readonly HbStatusCode SetUserError(HbErrorUnmanaged** error)
    {
        if (_category == HbErrorCategory.None)
        {
            return HbStatusCode.Ok;
        }

        if (error == null)
        {
            return HbStatusCode.Error;
        }

        if (*error != null)
        {
            return HbStatusCode.ErrorPointerNotFreed;
        }

        var hberr = new HbErrorUnmanaged();
        var box = new StrongBox<HbErrorUnmanaged>(hberr);

        var handle = GCHandle.Alloc(box, GCHandleType.Pinned);
        box.Value.SetErrorInformation(
            handle,
            _category,
            _code,
            description,
            _additionalInformation
        );

        fixed (HbErrorUnmanaged* ptr = &box.Value)
        {
            *error = ptr;
        }

        return HbStatusCode.Error;
    }

    public override string ToString() =>
        $"Error: {_category} {_code}: {description} {_additionalInformation}";

    public bool Equals(HbError other) => _category == other._category && _code == other._code;

    public override bool Equals(object obj) => obj is HbError other && Equals(other);

    public override int GetHashCode() => HashCode.Combine((int)_category, _code);

    public static bool operator ==(HbError left, HbError right) => left.Equals(right);

    public static bool operator !=(HbError left, HbError right) => !(left == right);
}
