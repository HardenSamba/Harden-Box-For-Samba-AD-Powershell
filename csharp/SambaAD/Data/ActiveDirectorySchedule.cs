using System;
using System.Buffers.Binary;
using System.Linq;

namespace SambaAD.Management;

// An hour of the day, as a replication schedule names it.
public enum HourOfDay
{
    Zero, One, Two, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Eleven, Twelve, Thirteen, Fourteen, Fifteen,
    Sixteen, Seventeen, Eighteen, Nineteen, Twenty, TwentyOne, TwentyTwo, TwentyThree,
}

// A quarter of an hour, as a replication schedule names it.
public enum MinuteOfHour
{
    Zero = 0,
    Fifteen = 15,
    Thirty = 30,
    FortyFive = 45,
}

// A replication schedule of a site, a site link or a connection: seven days of
// 24 hours of four quarters, each one on or off, from Sunday 00:00 UTC. It is
// stored in the schedule attribute as the SCHEDULE structure of [MS-ADTS]
// 6.1.4.5 (Size 188, Bandwidth 0, NumberOfSchedules 1, one SCHEDULE_HEADER of
// Type 0 at Offset 20, then 168 bytes, one per hour, the low four bits the
// quarters, bit 0 the first).
public sealed class ActiveDirectorySchedule
{
    private const int Hours = 7 * 24;
    private const int HeaderSize = 20;
    private const int Size = HeaderSize + Hours;

    public bool[,,] RawSchedule { get; set; } = new bool[7, 24, 4];

    public ActiveDirectorySchedule()
    {
    }

    public ActiveDirectorySchedule(ActiveDirectorySchedule schedule)
    {
        RawSchedule = (bool[,,])schedule.RawSchedule.Clone();
    }

    // Every quarter of the week off.
    public void ResetSchedule() => RawSchedule = new bool[7, 24, 4];

    // The same window on every day of the week.
    public void SetDailySchedule(HourOfDay fromHour, MinuteOfHour fromMinute, HourOfDay toHour, MinuteOfHour toMinute) =>
        SetSchedule(Enum.GetValues<DayOfWeek>(), fromHour, fromMinute, toHour, toMinute);

    public void SetSchedule(DayOfWeek[] days, HourOfDay fromHour, MinuteOfHour fromMinute, HourOfDay toHour, MinuteOfHour toMinute)
    {
        ArgumentNullException.ThrowIfNull(days);
        foreach (var day in days.Distinct())
        {
            SetSchedule(day, fromHour, fromMinute, toHour, toMinute);
        }
    }

    // Turns on the quarters of one day from the start given up to, not
    // including, the end given: Twenty, Zero to TwentyTwo, Thirty is 20:00 to
    // 22:30. A window that ends before it starts is refused.
    public void SetSchedule(DayOfWeek day, HourOfDay fromHour, MinuteOfHour fromMinute, HourOfDay toHour, MinuteOfHour toMinute)
    {
        int first = Quarter(fromHour, fromMinute);
        int end = Quarter(toHour, toMinute);
        if (end < first)
        {
            throw new ArgumentException($"The schedule window {fromHour}:{fromMinute} to {toHour}:{toMinute} ends before it starts.");
        }
        if (!Enum.IsDefined(day))
        {
            throw new ArgumentOutOfRangeException(nameof(day));
        }
        for (int quarter = first; quarter < end; quarter++)
        {
            RawSchedule[(int)day, quarter / 4, quarter % 4] = true;
        }
    }

    private static int Quarter(HourOfDay hour, MinuteOfHour minute)
    {
        if (!Enum.IsDefined(hour))
        {
            throw new ArgumentOutOfRangeException(nameof(hour));
        }
        if (!Enum.IsDefined(minute))
        {
            throw new ArgumentOutOfRangeException(nameof(minute));
        }
        return (int)hour * 4 + (int)minute / 15;
    }

    // The schedule as the schedule attribute stores it.
    public byte[] ToBytes()
    {
        var raw = Checked(RawSchedule);
        var bytes = new byte[Size];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0), Size);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(8), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(12), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(16), HeaderSize);
        for (int day = 0; day < 7; day++)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                int value = 0;
                for (int quarter = 0; quarter < 4; quarter++)
                {
                    if (raw[day, hour, quarter])
                    {
                        value |= 1 << quarter;
                    }
                }
                bytes[HeaderSize + day * 24 + hour] = (byte)value;
            }
        }
        return bytes;
    }

    // The schedule a schedule attribute holds, or null when the bytes are not
    // a SCHEDULE structure with an interval schedule.
    public static ActiveDirectorySchedule? FromBytes(byte[]? bytes)
    {
        if (bytes == null || bytes.Length < HeaderSize)
        {
            return null;
        }
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(8));
        for (int i = 0; i < count && 12 + i * 8 + 8 <= bytes.Length; i++)
        {
            uint type = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(12 + i * 8));
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16 + i * 8));
            if (type != 0 || offset + Hours > bytes.Length)
            {
                continue;
            }
            var schedule = new ActiveDirectorySchedule();
            for (int day = 0; day < 7; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    byte value = bytes[offset + day * 24 + hour];
                    for (int quarter = 0; quarter < 4; quarter++)
                    {
                        schedule.RawSchedule[day, hour, quarter] = (value & (1 << quarter)) != 0;
                    }
                }
            }
            return schedule;
        }
        return null;
    }

    private static bool[,,] Checked(bool[,,]? raw)
    {
        if (raw == null || raw.GetLength(0) != 7 || raw.GetLength(1) != 24 || raw.GetLength(2) != 4)
        {
            throw new ArgumentException("RawSchedule must be an array of 7 days by 24 hours by 4 quarters.");
        }
        return raw;
    }
}
