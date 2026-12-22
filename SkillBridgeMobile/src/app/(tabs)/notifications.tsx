import { useCallback, useState } from 'react';
import {
  ActivityIndicator,
  FlatList,
  Pressable,
  RefreshControl,
  StyleSheet,
  Text,
  View,
  Alert,
} from 'react-native';
import { useFocusEffect, useRouter } from 'expo-router';
import {
  getNotifications,
  markAllNotificationsAsRead,
  markNotificationAsRead,
  NotificationItem,
} from '../../lib/auth';

const COLORS = {
  background: '#F5F7FF',
  white: '#FFFFFF',
  primary: '#648FF0',
  secondary: '#8870E6',
  text: '#20243A',
  muted: '#858BA3',
  border: '#E8EAF4',
  unread: '#EEF2FF',
  success: '#16865B',
  danger: '#C64D5A',
};

function formatDate(value: string) {
  if (!value) return '';

  const date = new Date(value);

  if (Number.isNaN(date.getTime())) return '';

  return date.toLocaleString('fr-FR', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

function getNotificationIcon(type: string) {
  const value = (type || '').toLowerCase();

  if (value.includes('application') || value.includes('candidature')) {
    return '📩';
  }

  if (value.includes('message')) return '💬';
  if (value.includes('project') || value.includes('projet')) return '🚀';
  if (value.includes('meeting') || value.includes('réunion')) return '📅';

  return '🔔';
}

export default function NotificationsScreen() {
  const router = useRouter();

  const [notifications, setNotifications] = useState<NotificationItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [processing, setProcessing] = useState(false);
  const [error, setError] = useState('');

  const unreadCount = notifications.filter(item => !item.isRead).length;

  const loadNotifications = useCallback(async (showLoader = true) => {
    try {
      if (showLoader) setLoading(true);
      setError('');

      const data = await getNotifications();
      setNotifications(data);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : 'Impossible de charger les notifications.'
      );
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, []);

  useFocusEffect(
    useCallback(() => {
      loadNotifications();
    }, [loadNotifications])
  );

  const handleRefresh = () => {
    setRefreshing(true);
    loadNotifications(false);
  };

  const handleMarkAsRead = async (item: NotificationItem) => {
    if (item.isRead || processing) return;

    try {
      setProcessing(true);
      await markNotificationAsRead(item.notificationId);

      setNotifications(current =>
        current.map(notification =>
          notification.notificationId === item.notificationId
            ? { ...notification, isRead: true }
            : notification
        )
      );
    } catch (err) {
      Alert.alert(
        'Erreur',
        err instanceof Error
          ? err.message
          : 'Impossible de modifier cette notification.'
      );
    } finally {
      setProcessing(false);
    }
  };

  const handleMarkAllAsRead = async () => {
    if (unreadCount === 0 || processing) return;

    try {
      setProcessing(true);
      await markAllNotificationsAsRead();

      setNotifications(current =>
        current.map(item => ({ ...item, isRead: true }))
      );
    } catch (err) {
      Alert.alert(
        'Erreur',
        err instanceof Error
          ? err.message
          : 'Impossible de modifier les notifications.'
      );
    } finally {
      setProcessing(false);
    }
  };

  const renderNotification = ({ item }: { item: NotificationItem }) => (
    <Pressable
      style={[
        styles.notificationCard,
        !item.isRead && styles.unreadCard,
      ]}
      onPress={() => handleMarkAsRead(item)}
    >
      <View style={styles.iconContainer}>
        <Text style={styles.notificationIcon}>
          {getNotificationIcon(item.type)}
        </Text>
      </View>

      <View style={styles.notificationContent}>
        <View style={styles.titleRow}>
          <Text style={styles.notificationTitle} numberOfLines={2}>
            {item.title || 'Notification'}
          </Text>

          {!item.isRead && <View style={styles.unreadDot} />}
        </View>

        <Text style={styles.notificationMessage}>
          {item.message}
        </Text>

        <Text style={styles.notificationDate}>
          {formatDate(item.createdAt)}
        </Text>

        {!item.isRead && (
          <Text style={styles.unreadLabel}>Non lue</Text>
        )}
      </View>
    </Pressable>
  );

  return (
    <View style={styles.container}>
      <View style={styles.header}>
        <Pressable
          style={styles.backButton}
          onPress={() => router.replace('/dashboard')}
        >
          <Text style={styles.backText}>‹</Text>
        </Pressable>

        <View style={styles.headerTitleContainer}>
          <Text style={styles.headerTitle}>Notifications</Text>
          <Text style={styles.headerSubtitle}>
            Reste informé de ton activité
          </Text>
        </View>

        <View style={styles.bellContainer}>
          <Text style={styles.bell}>🔔</Text>
          {unreadCount > 0 && (
            <View style={styles.badge}>
              <Text style={styles.badgeText}>
                {unreadCount > 99 ? '99+' : unreadCount}
              </Text>
            </View>
          )}
        </View>
      </View>

      <View style={styles.summaryCard}>
        <View>
          <Text style={styles.summaryLabel}>Toutes les notifications</Text>
          <Text style={styles.summaryNumber}>
            {notifications.length}
          </Text>
        </View>

        <View style={styles.summaryRight}>
          <Text style={styles.unreadSummary}>
            {unreadCount} non lue{unreadCount > 1 ? 's' : ''}
          </Text>

          <Pressable
            onPress={handleMarkAllAsRead}
            disabled={unreadCount === 0 || processing}
            style={[
              styles.markAllButton,
              (unreadCount === 0 || processing) &&
                styles.disabledButton,
            ]}
          >
            <Text style={styles.markAllText}>
              Tout lire
            </Text>
          </Pressable>
        </View>
      </View>

      {loading ? (
        <View style={styles.center}>
          <ActivityIndicator size="large" color={COLORS.primary} />
          <Text style={styles.loadingText}>Chargement...</Text>
        </View>
      ) : error ? (
        <View style={styles.center}>
          <Text style={styles.errorIcon}>⚠️</Text>
          <Text style={styles.errorTitle}>Une erreur est survenue</Text>
          <Text style={styles.errorText}>{error}</Text>

          <Pressable
            style={styles.retryButton}
            onPress={() => loadNotifications()}
          >
            <Text style={styles.retryText}>Réessayer</Text>
          </Pressable>
        </View>
      ) : (
        <FlatList
          data={notifications}
          keyExtractor={item => String(item.notificationId)}
          renderItem={renderNotification}
          contentContainerStyle={
            notifications.length === 0
              ? styles.emptyList
              : styles.listContent
          }
          refreshControl={
            <RefreshControl
              refreshing={refreshing}
              onRefresh={handleRefresh}
              tintColor={COLORS.primary}
            />
          }
          ListEmptyComponent={
            <View style={styles.emptyContainer}>
              <Text style={styles.emptyIcon}>🔔</Text>
              <Text style={styles.emptyTitle}>
                Aucune notification
              </Text>
              <Text style={styles.emptyText}>
                Tes nouvelles notifications apparaîtront ici.
              </Text>
            </View>
          }
        />
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: COLORS.background,
  },
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingTop: 58,
    paddingHorizontal: 20,
    paddingBottom: 22,
  },
  backButton: {
    width: 42,
    height: 42,
    borderRadius: 14,
    backgroundColor: COLORS.white,
    justifyContent: 'center',
    alignItems: 'center',
    marginRight: 12,
  },
  backText: {
    fontSize: 32,
    lineHeight: 36,
    color: COLORS.text,
    marginTop: -4,
  },
  headerTitleContainer: {
    flex: 1,
  },
  headerTitle: {
    fontSize: 23,
    fontWeight: '800',
    color: COLORS.text,
  },
  headerSubtitle: {
    fontSize: 12,
    color: COLORS.muted,
    marginTop: 4,
  },
  bellContainer: {
    width: 44,
    height: 44,
    borderRadius: 15,
    backgroundColor: '#EAEFFF',
    alignItems: 'center',
    justifyContent: 'center',
  },
  bell: {
    fontSize: 21,
  },
  badge: {
    position: 'absolute',
    top: -5,
    right: -5,
    minWidth: 19,
    height: 19,
    borderRadius: 10,
    backgroundColor: COLORS.danger,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 4,
  },
  badgeText: {
    color: COLORS.white,
    fontSize: 10,
    fontWeight: '800',
  },
  summaryCard: {
    marginHorizontal: 20,
    marginBottom: 18,
    padding: 18,
    backgroundColor: COLORS.white,
    borderRadius: 20,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    elevation: 2,
    shadowColor: '#20243A',
    shadowOpacity: 0.05,
    shadowRadius: 10,
    shadowOffset: { width: 0, height: 3 },
  },
  summaryLabel: {
    color: COLORS.muted,
    fontSize: 12,
    fontWeight: '600',
  },
  summaryNumber: {
    color: COLORS.text,
    fontSize: 27,
    fontWeight: '800',
    marginTop: 4,
  },
  summaryRight: {
    alignItems: 'flex-end',
    gap: 9,
  },
  unreadSummary: {
    color: COLORS.secondary,
    fontSize: 12,
    fontWeight: '700',
  },
  markAllButton: {
    backgroundColor: '#EEF0FF',
    borderRadius: 10,
    paddingHorizontal: 13,
    paddingVertical: 8,
  },
  disabledButton: {
    opacity: 0.45,
  },
  markAllText: {
    color: COLORS.secondary,
    fontSize: 12,
    fontWeight: '800',
  },
  listContent: {
    paddingHorizontal: 20,
    paddingBottom: 35,
  },
  notificationCard: {
    flexDirection: 'row',
    backgroundColor: COLORS.white,
    borderRadius: 17,
    padding: 15,
    marginBottom: 12,
    borderWidth: 1,
    borderColor: COLORS.border,
  },
  unreadCard: {
    backgroundColor: COLORS.unread,
    borderColor: '#DCE4FF',
  },
  iconContainer: {
    width: 43,
    height: 43,
    borderRadius: 14,
    backgroundColor: '#E9EDFF',
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  notificationIcon: {
    fontSize: 20,
  },
  notificationContent: {
    flex: 1,
  },
  titleRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  notificationTitle: {
    flex: 1,
    color: COLORS.text,
    fontSize: 14,
    fontWeight: '800',
    marginRight: 8,
  },
  unreadDot: {
    width: 9,
    height: 9,
    borderRadius: 5,
    backgroundColor: COLORS.primary,
  },
  notificationMessage: {
    color: '#5F657D',
    fontSize: 13,
    lineHeight: 19,
    marginTop: 7,
  },
  notificationDate: {
    color: COLORS.muted,
    fontSize: 10,
    marginTop: 9,
  },
  unreadLabel: {
    color: COLORS.secondary,
    fontSize: 10,
    fontWeight: '800',
    marginTop: 5,
  },
  center: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 30,
  },
  loadingText: {
    color: COLORS.muted,
    marginTop: 12,
    fontSize: 13,
  },
  errorIcon: {
    fontSize: 35,
    marginBottom: 12,
  },
  errorTitle: {
    color: COLORS.text,
    fontSize: 17,
    fontWeight: '800',
  },
  errorText: {
    color: COLORS.muted,
    textAlign: 'center',
    marginTop: 8,
    lineHeight: 20,
  },
  retryButton: {
    backgroundColor: COLORS.primary,
    paddingHorizontal: 24,
    paddingVertical: 12,
    borderRadius: 12,
    marginTop: 18,
  },
  retryText: {
    color: COLORS.white,
    fontWeight: '800',
  },
  emptyList: {
    flexGrow: 1,
    justifyContent: 'center',
    paddingHorizontal: 30,
  },
  emptyContainer: {
    alignItems: 'center',
    justifyContent: 'center',
  },
  emptyIcon: {
    fontSize: 48,
    marginBottom: 15,
  },
  emptyTitle: {
    fontSize: 18,
    fontWeight: '800',
    color: COLORS.text,
  },
  emptyText: {
    color: COLORS.muted,
    textAlign: 'center',
    marginTop: 8,
    lineHeight: 20,
  },
});
