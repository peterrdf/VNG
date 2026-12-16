package org.vng;

import java.util.ArrayList;
import java.util.List;

import org.apache.jena.sparql.engine.binding.Binding;
import org.apache.jena.sparql.expr.Expr;
import org.apache.jena.sparql.expr.ExprEvalException;
import org.apache.jena.sparql.expr.NodeValue;
import org.apache.jena.sparql.expr.aggregate.Accumulator;
import org.apache.jena.sparql.expr.aggregate.AccumulatorFactory;
import org.apache.jena.sparql.function.FunctionEnv;

/**
 * SPARQL extension aggregate:
 *   vng:gmCollectionAgg(?base64Content) -> base64 geometry (xsd:string)
 */
public class CollectionAggregate {

    public static final AccumulatorFactory FACTORY =
        (agg, distinct) -> new CollectionAccumulator(agg.getExprList().get(0));

    private static class CollectionAccumulator implements Accumulator {

        private final Expr expr;
        private final List<String> values = new ArrayList<>();

        CollectionAccumulator(Expr expr) {
            this.expr = expr;
        }

        @Override
        public void accumulate(Binding binding, FunctionEnv env) {
            try {
                NodeValue nv = expr.eval(binding, env);
                if (nv.isString()) {
                    values.add(nv.getString());
                }
            } catch (ExprEvalException e) {
                // Unbound or erroneous row: skip it.
            }
        }

        @Override
        public NodeValue getValue() {
            if (values.isEmpty()) {
                throw new ExprEvalException("gmCollectionAgg: no values");
            }
            return CollectionFunction.create(values);
        }
    }
}