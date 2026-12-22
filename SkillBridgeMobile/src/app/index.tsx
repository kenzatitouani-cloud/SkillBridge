import React from 'react';
import { router } from 'expo-router';
import {
  StatusBar,
  StyleSheet,
  Text,
  TouchableOpacity,
  View,
  ScrollView,
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

export default function HomeScreen() {
  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar barStyle="dark-content" />
      <ScrollView contentContainerStyle={styles.container} showsVerticalScrollIndicator={false}>
        <View style={styles.header}>
          <View style={styles.logo}><Text style={styles.logoText}>S</Text></View>
          <Text style={styles.brand}>Skill<Text style={styles.brandAccent}>Bridge</Text></Text>
          <View style={styles.badge}><Text style={styles.badgeText}>MOBILE</Text></View>
        </View>

        <View style={styles.hero}>
          <View style={styles.illustration}>
            <View style={styles.circleOne} />
            <View style={styles.circleTwo} />
            <View style={styles.mainIcon}><Text style={styles.mainIconText}>S</Text></View>
            <View style={styles.floatingOne}><Text style={styles.floatingText}>✦</Text></View>
            <View style={styles.floatingTwo}><Text style={styles.floatingText}>✓</Text></View>
          </View>

          <Text style={styles.eyebrow}>YOUR CAREER, CONNECTED</Text>
          <Text style={styles.title}>Connect talent.{"\n"}<Text style={styles.accent}>Build your future.</Text></Text>
          <Text style={styles.description}>
            Discover opportunities, showcase your skills and collaborate with talented people.
            Your next opportunity starts here.
          </Text>
        </View>

        <View style={styles.features}>
          <View style={styles.feature}>
            <Text style={styles.featureIcon}>⌕</Text>
            <Text style={styles.featureTitle}>Discover</Text>
            <Text style={styles.featureText}>Find projects</Text>
          </View>
          <View style={styles.feature}>
            <Text style={styles.featureIcon}>✧</Text>
            <Text style={styles.featureTitle}>Showcase</Text>
            <Text style={styles.featureText}>Your skills</Text>
          </View>
          <View style={styles.feature}>
            <Text style={styles.featureIcon}>♧</Text>
            <Text style={styles.featureTitle}>Connect</Text>
            <Text style={styles.featureText}>Meet talent</Text>
          </View>
        </View>

        <TouchableOpacity style={styles.primaryButton} onPress={() => router.push('/login')} activeOpacity={0.85}>
          <Text style={styles.primaryText}>Get Started</Text>
          <Text style={styles.arrow}>→</Text>
        </TouchableOpacity>

        <TouchableOpacity style={styles.secondaryButton} onPress={() => router.push('/register')} activeOpacity={0.8}>
          <Text style={styles.secondaryText}>Create an account</Text>
        </TouchableOpacity>

        <Text style={styles.footer}>BUILD YOUR FUTURE WITH SKILLBRIDGE</Text>
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safeArea: { flex: 1, backgroundColor: '#F8F9FF' },
  container: { flexGrow: 1, paddingHorizontal: 25, paddingTop: 12, paddingBottom: 25 },
  header: { flexDirection: 'row', alignItems: 'center', marginBottom: 15 },
  logo: { width: 42, height: 42, borderRadius: 14, backgroundColor: '#648FF0', alignItems: 'center', justifyContent: 'center', marginRight: 10 },
  logoText: { color: '#FFFFFF', fontSize: 27, fontWeight: '900' },
  brand: { fontSize: 22, fontWeight: '800', color: '#202944' },
  brandAccent: { color: '#8870E6' },
  badge: { marginLeft: 'auto', backgroundColor: '#ECEBFF', borderRadius: 20, paddingHorizontal: 11, paddingVertical: 6 },
  badgeText: { color: '#7564D5', fontSize: 10, fontWeight: '800', letterSpacing: 1 },
  hero: { alignItems: 'center', marginTop: 8 },
  illustration: { width: 230, height: 205, alignItems: 'center', justifyContent: 'center', marginBottom: 8 },
  circleOne: { position: 'absolute', width: 190, height: 190, borderRadius: 95, backgroundColor: '#E9EDFF' },
  circleTwo: { position: 'absolute', width: 145, height: 145, borderRadius: 73, backgroundColor: '#DCDFFF' },
  mainIcon: { width: 100, height: 100, borderRadius: 32, backgroundColor: '#648FF0', alignItems: 'center', justifyContent: 'center', transform: [{ rotate: '-8deg' }], elevation: 9 },
  mainIconText: { fontSize: 67, fontWeight: '900', color: '#FFFFFF' },
  floatingOne: { position: 'absolute', right: 15, top: 25, width: 48, height: 48, borderRadius: 16, backgroundColor: '#FFFFFF', alignItems: 'center', justifyContent: 'center', elevation: 5 },
  floatingTwo: { position: 'absolute', left: 10, bottom: 22, width: 45, height: 45, borderRadius: 15, backgroundColor: '#8870E6', alignItems: 'center', justifyContent: 'center', elevation: 5 },
  floatingText: { color: '#8870E6', fontSize: 25, fontWeight: '800' },
  eyebrow: { color: '#8870E6', fontSize: 11, fontWeight: '800', letterSpacing: 2, marginTop: 5, marginBottom: 13 },
  title: { color: '#202944', fontSize: 34, lineHeight: 43, fontWeight: '900', textAlign: 'center' },
  accent: { color: '#7969DF' },
  description: { color: '#7B8298', fontSize: 14, lineHeight: 23, textAlign: 'center', marginTop: 14, paddingHorizontal: 8 },
  features: { flexDirection: 'row', justifyContent: 'space-between', marginTop: 27, marginBottom: 28 },
  feature: { width: '31%', alignItems: 'center' },
  featureIcon: { width: 43, height: 43, borderRadius: 14, backgroundColor: '#ECEEFF', textAlign: 'center', textAlignVertical: 'center', overflow: 'hidden', color: '#7868D9', fontSize: 25, marginBottom: 8 },
  featureTitle: { color: '#303A56', fontSize: 12, fontWeight: '800' },
  featureText: { color: '#9299AB', fontSize: 10, marginTop: 4 },
  primaryButton: { height: 56, borderRadius: 17, backgroundColor: '#6D7FE8', flexDirection: 'row', alignItems: 'center', justifyContent: 'center', elevation: 5 },
  primaryText: { color: '#FFFFFF', fontSize: 16, fontWeight: '800' },
  arrow: { color: '#FFFFFF', fontSize: 23, marginLeft: 12 },
  secondaryButton: { height: 53, borderRadius: 17, borderWidth: 1.5, borderColor: '#DCDDF5', alignItems: 'center', justifyContent: 'center', marginTop: 12, backgroundColor: '#FFFFFF' },
  secondaryText: { color: '#6F68C9', fontSize: 14, fontWeight: '700' },
  footer: { textAlign: 'center', color: '#A5A9B8', fontSize: 9, fontWeight: '700', letterSpacing: 1.3, marginTop: 22 },
});
