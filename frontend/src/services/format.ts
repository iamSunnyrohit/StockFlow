const currency = new Intl.NumberFormat('en-IN', {
  style: 'currency',
  currency: 'INR',
  maximumFractionDigits: 0,
})

const number = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 3 })

export const formatCurrency = (value: number) => currency.format(value)

export const formatNumber = (value: number) => number.format(value)
