using Lucene.Net.Util;
using System.Globalization;

namespace VNGPortal.Workflows
{
    public abstract class Value
    {
        protected Value() { }

        public abstract string GetValue();
    }

    public class StringValue : Value
    {
        public StringValue(string value)
        {
            Value = value;
        }

        public override string GetValue()
        {
            return Value;
        }

        public string Value { get; set; }
    }

    public class IntValue : Value
    {
        public IntValue(int value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public int Value { get; set; }
        
    }

    public class DoubleValue : Value
    {
        public DoubleValue(double value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public double Value { get; set; }
    }    

    public class LongValue : Value
    {
        public LongValue(long value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public long Value { get; set; }
    }

    public class FloatValue : Value
    {
        public FloatValue(float value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public float Value { get; set; }
    }

    public class DecimalValue : Value
    {
        public DecimalValue(decimal value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public decimal Value { get; set; }
    }

    public class ShortValue : Value
    {
        public ShortValue(short value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public short Value { get; set; }
    }

    public class ByteValue : Value
    {
        public ByteValue(byte value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public byte Value { get; set; }
    }

    public class CharValue : Value
    {
        public CharValue(char value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public char Value { get; set; }
    }

    public class GuidValue : Value
    {
        public GuidValue(Guid value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public Guid Value { get; set; }
    }

    public class BoolValue : Value
    {
        public BoolValue(bool value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public bool Value { get; set; }
    }

    public class DateTimeValue : Value
    {
        public DateTimeValue(DateTime value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public DateTime Value { get; set; }
    }

    public class  StringListValue : Value
    {
        public StringListValue(List<string> value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return string.Join(" ", Value); // SPARQL query lists are space-separated
        }

        public List<string> Value { get; set; }
    }
}
