using Lucene.Net.Util;
using System.Globalization;

namespace VNGPortal.Workflows
{
    public class Value : Object
    {
        protected Value() { }

        public override string ToString()
        {
            throw new NotImplementedException("ToString() method must be implemented in derived classes.");
        }
    }

    public class StringValue : Value
    {
        public StringValue(string value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Value;
        }

        public string Value { get; }
    }

    public class IntValue : Value
    {
        public IntValue(int value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public int Value { get; }
        
    }

    public class DoubleValue : Value
    {
        public DoubleValue(double value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public double Value { get; }
    }    

    public class LongValue : Value
    {
        public LongValue(long value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public long Value { get; }
    }

    public class FloatValue : Value
    {
        public FloatValue(float value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public float Value { get; }
    }

    public class DecimalValue : Value
    {
        public DecimalValue(decimal value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public decimal Value { get; }
    }

    public class ShortValue : Value
    {
        public ShortValue(short value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public short Value { get; }
    }

    public class ByteValue : Value
    {
        public ByteValue(byte value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public byte Value { get; }
    }

    public class CharValue : Value
    {
        public CharValue(char value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public char Value { get; }
    }

    public class GuidValue : Value
    {
        public GuidValue(Guid value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public Guid Value { get; }
    }

    public class BoolValue : Value
    {
        public BoolValue(bool value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public bool Value { get; }
    }

    public class DateTimeValue : Value
    {
        public DateTimeValue(DateTime value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public DateTime Value { get; }
    }

    public class  StringListValue : Value
    {
        public StringListValue(List<string> value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return string.Join(" ", Value); // SPARQL query lists are space-separated
        }

        public List<string> Value { get; }
    }
}
