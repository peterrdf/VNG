using Lucene.Net.Util;
using System.Globalization;

namespace VNGPortal.Workflows
{
    public abstract class Variable
    {
        protected Variable() { }

        public abstract string GetValue();
    }

    public class StringVariable : Variable
    {
        public StringVariable(string value)
        {
            Value = value;
        }

        public override string GetValue()
        {
            return Value;
        }

        public string Value { get; set; }
    }

    public class IntVariable : Variable
    {
        public IntVariable(int value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public int Value { get; set; }
        
    }

    public class DoubleVariable : Variable
    {
        public DoubleVariable(double value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public double Value { get; set; }
    }    

    public class LongVariable : Variable
    {
        public LongVariable(long value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public long Value { get; set; }
    }

    public class FloatVariable : Variable
    {
        public FloatVariable(float value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public float Value { get; set; }
    }

    public class DecimalVariable : Variable
    {
        public DecimalVariable(decimal value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public decimal Value { get; set; }
    }

    public class ShortVariable : Variable
    {
        public ShortVariable(short value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public short Value { get; set; }
    }

    public class ByteVariable : Variable
    {
        public ByteVariable(byte value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }
        
        public byte Value { get; set; }
    }

    public class CharVariable : Variable
    {
        public CharVariable(char value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public char Value { get; set; }
    }

    public class GuidVariable : Variable
    {
        public GuidVariable(Guid value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public Guid Value { get; set; }
    }

    public class BoolVariable : Variable
    {
        public BoolVariable(bool value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public bool Value { get; set; }
    }

    public class DateTimeVariable : Variable
    {
        public DateTimeVariable(DateTime value)
        {
            Value = value;
        }
        
        public override string GetValue()
        {
            return Convert.ToString(Value, CultureInfo.InvariantCulture);
        }

        public DateTime Value { get; set; }
    }

    public class  StringListVariable : Variable
    {
        public StringListVariable(List<string> value)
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
