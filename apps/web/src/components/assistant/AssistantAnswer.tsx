import Markdown from "react-markdown";
import remarkGfm from "remark-gfm";

function textContent(node: React.ReactNode): string {
  if (node == null || typeof node === "boolean") return "";
  if (typeof node === "string" || typeof node === "number") return String(node);
  if (Array.isArray(node)) return node.map(textContent).join("");
  if (typeof node === "object" && "props" in node) {
    return textContent((node as { props: { children?: React.ReactNode } }).props.children);
  }
  return "";
}

function isNumericCell(node: React.ReactNode): boolean {
  const text = textContent(node).trim();
  return text.length > 0 && /^-?[\d.,]+(\s*[A-Za-z%]+)?$/.test(text);
}

export function AssistantAnswer({ answer }: { answer: string }) {
  return (
    <div className="min-w-0 space-y-2 text-[14px] leading-[1.6] text-ink [overflow-wrap:anywhere]">
      <Markdown
        skipHtml
        unwrapDisallowed
        allowedElements={[
          "p", "strong", "em", "del", "ul", "ol", "li", "blockquote", "code", "pre", "br",
          "h1", "h2", "h3", "h4", "h5", "h6", "table", "thead", "tbody", "tr", "th", "td",
        ]}
        remarkPlugins={[remarkGfm]}
        components={{
          h1: AnswerHeading,
          h2: AnswerHeading,
          h3: AnswerHeading,
          h4: AnswerHeading,
          h5: AnswerHeading,
          h6: AnswerHeading,
          li: ({ children }) => <li className="pl-1">{children}</li>,
          ol: ({ children, start }) => <ol start={start} className="list-decimal space-y-1 pl-5">{children}</ol>,
          ul: ({ children }) => <ul className="list-disc space-y-1 pl-5">{children}</ul>,
          blockquote: ({ children }) => <blockquote className="border-l border-line-strong pl-3 text-pebble">{children}</blockquote>,
          pre: ({ children }) => <pre className="overflow-x-auto rounded-sm bg-hover p-2">{children}</pre>,
          table: ({ children }) => (
            <div
              className="max-w-full overflow-x-auto"
              tabIndex={0}
              role="region"
              aria-label="Table"
            >
              <table className="min-w-full border-collapse text-left text-xs tabular-nums">{children}</table>
            </div>
          ),
          th: ({ children }) => (
            <th
              scope="col"
              className="border border-hairline bg-hover px-2 py-1.5 font-semibold [overflow-wrap:normal] [word-break:normal] whitespace-nowrap"
            >
              {children}
            </th>
          ),
          td: ({ children }) => (
            <td
              className={`border border-hairline px-2 py-1.5 [overflow-wrap:normal] [word-break:normal]${
                isNumericCell(children) ? " whitespace-nowrap" : ""
              }`}
            >
              {children}
            </td>
          ),
        }}
      >
        {answer}
      </Markdown>
    </div>
  );
}

function AnswerHeading({ children }: { children?: React.ReactNode }) {
  return <h4 className="pt-1 font-semibold">{children}</h4>;
}
