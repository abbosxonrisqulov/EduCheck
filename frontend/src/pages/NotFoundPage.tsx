import { Link } from 'react-router'
import { EmptyState } from '../components/ui'

export function NotFoundPage() {
  return (
    <EmptyState title="Sahifa topilmadi">
      <Link to="/" className="btn btn--primary">
        Bosh sahifaga qaytish
      </Link>
    </EmptyState>
  )
}
