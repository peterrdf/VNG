package org.vng;

import org.apache.jena.atlas.json.JSON;
import org.apache.jena.atlas.json.JsonObject;
import org.apache.jena.atlas.json.JsonValue;
import org.apache.jena.sparql.expr.*;
import org.apache.jena.sparql.function.FunctionBase4;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;

import java.net.URI;
import java.net.URLEncoder;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.Duration;

public class fnGetBBLRequirementFunction extends FunctionBase4 {

    private static final Logger LOG = LoggerFactory.getLogger(fnGetBBLRequirementFunction.class);
    private static final HttpClient HTTP_CLIENT = HttpClient.newBuilder()
            .connectTimeout(Duration.ofMinutes(5))
            .build();

    private static final String SERVICE_BASE_URL = "http://vngservice:8080";

    @Override
    public NodeValue exec(NodeValue article, NodeValue useFunction, NodeValue subject, NodeValue date) {
        if (!article.isString() || !useFunction.isString() || !subject.isString() || !date.isString())
            throw new ExprEvalException("fnGetBBLRequirement: expected 4 strings, got: "
                    + article + ", " + useFunction + ", " + subject + ", " + date);

        try {
            URI uri = URI.create(SERVICE_BASE_URL + "/Functions?handler=GetBBLRequirement");

            String formBody = "article=" + encode(article.getString())
                    + "&useFunction=" + encode(useFunction.getString())
                    + "&subject=" + encode(subject.getString())
                    + "&date=" + encode(date.getString());

            HttpRequest request = HttpRequest.newBuilder()
                    .uri(uri)
                    .timeout(Duration.ofMinutes(5))
                    .header("Content-Type", "application/x-www-form-urlencoded")
                    .POST(HttpRequest.BodyPublishers.ofString(formBody))
                    .build();

            HttpResponse<String> response = HTTP_CLIENT.send(
                    request, HttpResponse.BodyHandlers.ofString());

            LOG.debug("fnGetBBLRequirement: response status={} body={}", response.statusCode(), response.body());

            if (response.statusCode() != 200) {
                LOG.error("fnGetBBLRequirement: HTTP error {} from service: {}", response.statusCode(), response.body());
                throw new ExprEvalException(
                        "fnGetBBLRequirement: HTTP error " + response.statusCode()
                        + " from service: " + response.body());
            }

            JsonObject json = JSON.parse(response.body()).getAsObject();
            JsonValue value = json.get("value");

            if (value == null || !value.isNumber()) {
                LOG.error("fnGetBBLRequirement: unexpected response: {}", response.body());
                throw new ExprEvalException(
                        "fnGetBBLRequirement: missing or non-numeric 'value' in response: " + response.body());
            }

            return NodeValue.makeDouble(value.getAsNumber().value().doubleValue());

        } catch (ExprEvalException e) {
            throw e;
        } catch (Exception e) {
            LOG.error("fnGetBBLRequirement: HTTP call failed", e);
            throw new ExprEvalException("fnGetBBLRequirement: HTTP call failed: " + e.getMessage(), e);
        }
    }

    private static String encode(String value) {
        return URLEncoder.encode(value, StandardCharsets.UTF_8);
    }
}