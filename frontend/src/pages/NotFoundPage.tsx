import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { EmptyState } from '../components/ui'

export function NotFoundPage() {
  const { t } = useTranslation()
  return (
    <EmptyState title={t('notFound.title')}>
      <Link to="/" className="btn btn--primary">
        {t('notFound.home')}
      </Link>
    </EmptyState>
  )
}
