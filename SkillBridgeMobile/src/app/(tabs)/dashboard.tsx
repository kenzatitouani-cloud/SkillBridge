import React, { useEffect, useState } from 'react';
import { router } from 'expo-router';
import {
  ActivityIndicator,
  Alert,
  StyleSheet,
  Text,
  TouchableOpacity,
  View,
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import {
  getMe,
  getNotifications,
  logout,
  User,
} from '../../lib/auth';

export default function DashboardScreen() {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const [unreadCount, setUnreadCount] = useState(0);

  useEffect(() => {
    let active = true;

    getMe()
      .then(data => {
        if (active) setUser(data);
      })
      .catch(async error => {
        await logout();
        if (active) {
          Alert.alert(
            'Session expirée',
            error instanceof Error ? error.message : 'Reconnecte-toi.'
          );
          router.replace('/login');
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    getNotifications()
      .then(data => {
        if (active) {
          setUnreadCount(data.filter(item => !item.isRead).length);
        }
      })
      .catch(() => {
        // Le Dashboard reste accessible même si les notifications ne chargent pas.
      });

    return () => {
      active = false;
    };
  }, []);

  const handleLogout = async () => {
    await logout();
    router.replace('/');
  };

  if (loading) {
    return (
      <SafeAreaView style={styles.safe}>
        <ActivityIndicator size="large" color="#6D7FE8" />
        <Text style={styles.loadingText}>Chargement de ton profil...</Text>
      </SafeAreaView>
    );
  }

  if (!user) return null;

  return (
    <SafeAreaView style={styles.safe}>
      <View style={styles.container}>
        <View style={styles.header}>
          <View style={styles.logo}>
            <Text style={styles.logoText}>S</Text>
          </View>
          <Text style={styles.brand}>
            Skill<Text style={styles.accent}>Bridge</Text>
          </Text>
        </View>

        <Text style={styles.welcome}>Bienvenue,</Text>
        <Text style={styles.name}>{user.fullName}</Text>
        <Text style={styles.description}>
          Tu es maintenant connecté à SkillBridge Mobile.
        </Text>

        <View style={styles.card}>
          <Text style={styles.cardTitle}>MON ESPACE</Text>

          <Text style={styles.label}>Nom complet</Text>
          <Text style={styles.value}>{user.fullName}</Text>

          <View style={styles.separator} />

          <Text style={styles.label}>Adresse email</Text>
          <Text style={styles.value}>{user.email}</Text>

          <View style={styles.separator} />

          <Text style={styles.label}>Rôle</Text>
          <Text style={styles.role}>{user.role}</Text>

          <View style={styles.separator} />

          <Text style={styles.label}>Identifiant</Text>
          <Text style={styles.value}>{user.userId}</Text>
        </View>

        <TouchableOpacity
          style={styles.button}
          onPress={() => router.push('/profile')}
        >
          <Text style={styles.buttonText}>
            Voir mon profil complet  →
          </Text>
        </TouchableOpacity>

        <TouchableOpacity
          style={styles.applicationsButton}
          onPress={() => router.push('/applications')}
        >
          <Text style={styles.applicationsButtonText}>
            Mes candidatures  →
          </Text>
        </TouchableOpacity>

        <TouchableOpacity
          style={styles.notificationsButton}
          onPress={() => router.push('/notifications')}
        >
          <View style={styles.notificationButtonContent}>
            <Text style={styles.notificationsButtonText}>
              🔔  Notifications
            </Text>

            {unreadCount > 0 && (
              <View style={styles.unreadBadge}>
                <Text style={styles.unreadBadgeText}>
                  {unreadCount > 99 ? '99+' : unreadCount}
                </Text>
              </View>
            )}
          </View>
        </TouchableOpacity>

        <TouchableOpacity
          style={styles.logoutButton}
          onPress={handleLogout}
        >
          <Text style={styles.logoutText}>Se déconnecter</Text>
        </TouchableOpacity>
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: {
    flex: 1,
    backgroundColor: '#F8F9FF',
    justifyContent: 'center',
  },
  container: {
    flex: 1,
    padding: 25,
    paddingTop: 35,
  },
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 55,
  },
  logo: {
    width: 43,
    height: 43,
    borderRadius: 14,
    backgroundColor: '#648FF0',
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 10,
  },
  logoText: {
    color: '#FFFFFF',
    fontSize: 28,
    fontWeight: '900',
  },
  brand: {
    color: '#202944',
    fontSize: 22,
    fontWeight: '900',
  },
  accent: {
    color: '#8870E6',
  },
  welcome: {
    color: '#858CA0',
    fontSize: 17,
  },
  name: {
    color: '#202944',
    fontSize: 30,
    fontWeight: '900',
    marginTop: 5,
  },
  description: {
    color: '#858CA0',
    fontSize: 14,
    marginTop: 9,
    marginBottom: 28,
  },
  card: {
    backgroundColor: '#FFFFFF',
    borderRadius: 20,
    padding: 21,
    borderWidth: 1,
    borderColor: '#ECEEFF',
  },
  cardTitle: {
    color: '#8870E6',
    fontSize: 11,
    fontWeight: '900',
    letterSpacing: 1.5,
    marginBottom: 20,
  },
  label: {
    color: '#9299AB',
    fontSize: 11,
    marginBottom: 5,
  },
  value: {
    color: '#303A56',
    fontSize: 15,
    fontWeight: '700',
  },
  role: {
    color: '#7969DF',
    fontSize: 14,
    fontWeight: '900',
  },
  separator: {
    height: 1,
    backgroundColor: '#F0F1F8',
    marginVertical: 14,
  },
  button: {
    height: 54,
    borderRadius: 16,
    backgroundColor: '#6D7FE8',
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 22,
  },
  buttonText: {
    color: '#FFFFFF',
    fontSize: 15,
    fontWeight: '800',
  },
  applicationsButton: {
    height: 50,
    borderRadius: 16,
    backgroundColor: '#FFFFFF',
    borderWidth: 1,
    borderColor: '#DCDFFF',
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 12,
  },
  applicationsButtonText: {
    color: '#7969DF',
    fontSize: 14,
    fontWeight: '800',
  },
  notificationsButton: {
    height: 50,
    borderRadius: 16,
    backgroundColor: '#EEF0FF',
    borderWidth: 1,
    borderColor: '#DCDFFF',
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 12,
  },
  notificationButtonContent: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
  },
  notificationsButtonText: {
    color: '#7969DF',
    fontSize: 14,
    fontWeight: '800',
  },
  unreadBadge: {
    minWidth: 21,
    height: 21,
    borderRadius: 11,
    backgroundColor: '#C64D5A',
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 5,
    marginLeft: 9,
  },
  unreadBadgeText: {
    color: '#FFFFFF',
    fontSize: 10,
    fontWeight: '900',
  },
  logoutButton: {
    height: 50,
    borderRadius: 16,
    backgroundColor: '#FFFFFF',
    borderWidth: 1,
    borderColor: '#E5E8F4',
    alignItems: 'center',
    justifyContent: 'center',
    marginTop: 12,
  },
  logoutText: {
    color: '#737B91',
    fontSize: 14,
    fontWeight: '800',
  },
  loadingText: {
    textAlign: 'center',
    color: '#858CA0',
    marginTop: 15,
  },
});
