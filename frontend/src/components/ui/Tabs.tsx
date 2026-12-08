export interface TabItem {
  value: string
  label: string
}

export interface TabsProps {
  items: TabItem[]
  value: string
  onChange: (value: string) => void
}

export function Tabs({ items, value, onChange }: TabsProps) {
  return (
    <div role="tablist" className="flex flex-wrap gap-2">
      {items.map((item) => {
        const isActive = item.value === value
        return (
          <button
            key={item.value}
            type="button"
            role="tab"
            aria-selected={isActive}
            onClick={() => onChange(item.value)}
            className={`rounded-xl px-4 py-2 text-sm font-medium transition ${
              isActive
                ? 'bg-primary-600 text-white'
                : 'text-ink-600 hover:bg-canvas hover:text-ink-900'
            }`}
          >
            {item.label}
          </button>
        )
      })}
    </div>
  )
}