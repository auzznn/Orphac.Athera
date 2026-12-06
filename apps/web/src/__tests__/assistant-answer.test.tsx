import { render, screen } from "@testing-library/react";
import { expect, it } from "vitest";
import { AssistantAnswer } from "@/components/assistant/AssistantAnswer";

it("renders Markdown emphasis, lists and tables without active model-supplied content", () => {
  render(<AssistantAnswer answer={`
- **Open orders**
- Closed orders

| Site | Quantity |
| --- | --- |
| Jakarta | 12 |

[Outside link](https://example.com) ![External image](https://example.com/pixel)

<a href="https://example.com">Raw link</a>
<img src="https://example.com/pixel" onerror="alert(1)" />
`} />);
  expect(screen.getByRole("list")).toBeInTheDocument();
  expect(screen.getByText("Open orders").tagName).toBe("STRONG");
  expect(screen.getByRole("table")).toBeInTheDocument();
  expect(screen.getByRole("cell", { name: "12" })).toBeInTheDocument();
  expect(screen.getByText("Outside link")).toBeInTheDocument();
  expect(screen.queryByRole("link")).not.toBeInTheDocument();
  expect(screen.queryByRole("img")).not.toBeInTheDocument();
});
