export function createLogger({
  application = "Reporting.API"
} = {}) {
  function write(level, messageTemplate, properties = {}) {
    const exception = properties instanceof Error ? properties.stack : undefined;
    const eventProperties = properties instanceof Error ? {} : properties;
    const event = {
      Timestamp: new Date().toISOString(),
      Level: level,
      MessageTemplate: messageTemplate,
      Application: application,
      Properties: eventProperties
    };

    if (exception) {
      event.Exception = exception;
    }

    const serialized = JSON.stringify(event);
    if (level === "Error") {
      console.error(serialized);
    } else if (level === "Warning") {
      console.warn(serialized);
    } else {
      console.info(serialized);
    }
  }

  return {
    information: (messageTemplate, properties) =>
      write("Information", messageTemplate, properties),
    info: (messageTemplate, properties) =>
      write("Information", messageTemplate, properties),
    warning: (messageTemplate, properties) =>
      write("Warning", messageTemplate, properties),
    warn: (messageTemplate, properties) =>
      write("Warning", messageTemplate, properties),
    error: (messageTemplate, properties) =>
      write("Error", messageTemplate, properties)
  };
}
