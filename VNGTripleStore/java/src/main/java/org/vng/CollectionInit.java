package org.vng;

import org.apache.jena.sparql.expr.NodeValue;
import org.apache.jena.sparql.expr.aggregate.AggregateRegistry;
import org.apache.jena.sparql.function.FunctionRegistry;
import org.apache.jena.sys.JenaSubsystemLifecycle;

public class CollectionInit implements JenaSubsystemLifecycle {

    private static final String FN_URI = "http://vng.nl/geometry-ext.ttl#gmCollection";
    private static final String AGG_URI = "http://vng.nl/geometry-ext.ttl#gmCollectionAgg";

    @Override
    public void start() {
        FunctionRegistry.get().put(FN_URI, CollectionFunction.class);
        AggregateRegistry.register(AGG_URI, CollectionAggregate.FACTORY, NodeValue.nvEmptyString.asNode());
        System.out.println("[CollectionInit] Registered: " + FN_URI + ", " + AGG_URI);
    }

    @Override public void stop() {}
    @Override public int level() { return 101; }
}